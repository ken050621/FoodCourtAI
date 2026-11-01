import os
import psycopg2
import pandas as pd
from mlxtend.frequent_patterns import apriori, association_rules
from datetime import datetime

# Load local .env file if it exists without external dependencies
env_path = os.path.join(os.path.dirname(__file__), '.env')
if os.path.exists(env_path):
    with open(env_path, 'r') as f:
        for line in f:
            if '=' in line and not line.startswith('#'):
                k, v = line.strip().split('=', 1)
                os.environ[k] = v

# ==========================================
# CONFIGURATION & THRESHOLDS
# ==========================================
DB_HOST = "127.0.0.1"
DB_NAME = "FoodCourtDB"
DB_USER = "postgres"
DB_PORT = "5432"
DB_PASSWORD = os.environ.get("DB_PASSWORD", "")

MIN_SUPPORT = 0.05
MIN_CONFIDENCE = 0.2
MIN_LIFT = 1.0
# ==========================================

def get_db_connection():
    return psycopg2.connect(
        host=DB_HOST,
        database=DB_NAME,
        user=DB_USER,
        password=DB_PASSWORD,
        port=DB_PORT
    )

def main():
    print(f"--- Apriori Rule Generation Engine ---")
    print(f"Connecting to database {DB_NAME} on {DB_HOST}...")
    
    try:
        conn = get_db_connection()
    except Exception as e:
        print(f"[ERROR] Failed to connect to database: {e}")
        return

    # 1. READ-ONLY CHECK: Fetch transactions
    query = """
    SELECT o."OrderId", oi."MenuItemId", mi."Name"
    FROM "Orders" o
    JOIN "VendorOrders" vo ON o."OrderId" = vo."OrderId"
    JOIN "OrderItems" oi ON vo."VendorOrderId" = oi."VendorOrderId"
    JOIN "MenuItems" mi ON oi."MenuItemId" = mi."MenuItemId"
    WHERE o."PaymentStatus" = 'Paid' OR o."PaymentMethod" = 'cash'
    """
    
    df = pd.read_sql_query(query, conn)
    
    if df.empty:
        print("[INFO] No completed transactions found in the database. Cannot run Apriori.")
        conn.close()
        return

    # Metrics
    num_transactions = df['OrderId'].nunique()
    num_items = df['MenuItemId'].nunique()
    items_per_transaction = df.groupby('OrderId')['MenuItemId'].nunique()
    multi_item_transactions = (items_per_transaction > 1).sum()

    print("\n--- Data Read-Only Check ---")
    print(f"Valid completed transactions: {num_transactions}")
    print(f"Unique menu items: {num_items}")
    print(f"Transactions with >1 items: {multi_item_transactions}")
    
    if multi_item_transactions == 0:
        print("[INFO] Not enough transactions with multiple items to generate association rules.")
        conn.close()
        return
        
    print("\nProceeding with rule generation...")

    # 2. TRANSFORM DATA FOR APRIORI
    # Group by OrderId and MenuItemId, count occurrences, unstack to pivot table
    # We treat items as binary: 1 if in order, 0 if not (ignoring quantities).
    basket = df.groupby(['OrderId', 'MenuItemId'])['MenuItemId'].count().unstack().fillna(0)
    
    # Convert to 1/0
    basket = basket.map(lambda x: 1 if x > 0 else 0).astype(bool)

    # 3. RUN APRIORI
    print(f"Running apriori (min_support={MIN_SUPPORT})...")
    try:
        frequent_itemsets = apriori(basket, min_support=MIN_SUPPORT, use_colnames=True)
    except Exception as e:
        print(f"[ERROR] Apriori failed: {e}")
        conn.close()
        return

    if frequent_itemsets.empty:
        print("[INFO] 0 frequent itemsets generated. Try lowering MIN_SUPPORT.")
        conn.close()
        return
        
    print(f"Generated {len(frequent_itemsets)} frequent itemsets.")

    # 4. GENERATE ASSOCIATION RULES
    print(f"Generating rules (min_confidence={MIN_CONFIDENCE})...")
    try:
        rules = association_rules(frequent_itemsets, metric="confidence", min_threshold=MIN_CONFIDENCE)
    except Exception as e:
        print(f"[ERROR] Association rules generation failed: {e}")
        conn.close()
        return
        
    if rules.empty:
        print("[INFO] 0 association rules generated. Try lowering MIN_CONFIDENCE.")
        conn.close()
        return

    # Filter by lift
    rules = rules[rules['lift'] >= MIN_LIFT]
    print(f"Generated {len(rules)} association rules (lift >= {MIN_LIFT}).")
    
    if rules.empty:
        print("[INFO] 0 rules left after lift filter.")
        conn.close()
        return

    # Filter to exactly 1 antecedent and 1 consequent for DB schema compatibility
    rules['antecedent_len'] = rules['antecedents'].apply(lambda x: len(x))
    rules['consequent_len'] = rules['consequents'].apply(lambda x: len(x))
    rules = rules[(rules['antecedent_len'] == 1) & (rules['consequent_len'] == 1)]
    
    if rules.empty:
        print("[INFO] 0 1-to-1 association rules available.")
        conn.close()
        return

    print(f"Filtered to {len(rules)} 1-to-1 association rules.")

    # 5. UPDATE DATABASE
    # Create item name map for pretty printing
    item_map = dict(zip(df['MenuItemId'], df['Name']))

    cursor = conn.cursor()
    inserted_updated = 0
    generated_pairs = []

    print("\n--- Example Generated Rules ---")
    
    try:
        for index, row in rules.iterrows():
            ant_id = list(row['antecedents'])[0]
            con_id = list(row['consequents'])[0]
            support = float(row['support'])
            confidence = float(row['confidence'])
            # Database column "Lift" has precision NUMERIC(5, 4), which supports a max value of 9.9999.
            # Clamp lift to 9.9999 to prevent PostgreSQL numeric field overflow while preserving schema.
            lift = min(float(row['lift']), 9.9999)
            
            generated_pairs.append((ant_id, con_id))
            
            if inserted_updated < 5:
                ant_name = item_map.get(ant_id, str(ant_id))
                con_name = item_map.get(con_id, str(con_id))
                print(f"Rule: [{ant_name}] -> [{con_name}] (Support: {support:.4f}, Conf: {confidence:.4f}, Lift: {lift:.4f})")
            
            # Upsert
            upsert_query = """
                INSERT INTO "AssociationRules" ("AntecedentItemId", "ConsequentItemId", "Support", "Confidence", "Lift", "UpdatedAt")
                VALUES (%s, %s, %s, %s, %s, CURRENT_TIMESTAMP)
                ON CONFLICT ("AntecedentItemId", "ConsequentItemId")
                DO UPDATE SET 
                    "Support" = EXCLUDED."Support",
                    "Confidence" = EXCLUDED."Confidence",
                    "Lift" = EXCLUDED."Lift",
                    "UpdatedAt" = EXCLUDED."UpdatedAt";
            """
            cursor.execute(upsert_query, (ant_id, con_id, support, confidence, lift))
            inserted_updated += 1
            
        # Delete stale rules (ones that weren't generated in this run)
        # We can do this efficiently by passing the valid pairs
        # But to be safe in SQL, we can just delete where UpdatedAt is old.
        # Wait, the easiest way is to delete rules that don't match our valid pairs.
        # Let's fetch all existing pairs first
        cursor.execute('SELECT "AntecedentItemId", "ConsequentItemId" FROM "AssociationRules"')
        existing_pairs = set(cursor.fetchall())
        current_pairs = set(generated_pairs)
        
        stale_pairs = existing_pairs - current_pairs
        
        for stale in stale_pairs:
            cursor.execute('DELETE FROM "AssociationRules" WHERE "AntecedentItemId" = %s AND "ConsequentItemId" = %s', stale)
            
        conn.commit()
        
        cursor.execute('SELECT COUNT(*) FROM "AssociationRules"')
        final_count = cursor.fetchone()[0]
        
        print("\n--- Execution Summary ---")
        print(f"Transactions processed: {num_transactions}")
        print(f"Frequent itemsets generated: {len(frequent_itemsets)}")
        print(f"Association rules generated: {len(rules)}")
        print(f"Rules inserted/updated: {inserted_updated}")
        print(f"Stale rules removed: {len(stale_pairs)}")
        print(f"Final AssociationRules row count: {final_count}")
        
    except Exception as e:
        conn.rollback()
        print(f"[ERROR] Database update failed: {e}")
    finally:
        cursor.close()
        conn.close()

if __name__ == "__main__":
    main()
