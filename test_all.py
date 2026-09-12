from playwright.sync_api import sync_playwright

def run():
    with sync_playwright() as p:
        browser = p.chromium.launch(headless=True)
        page = browser.new_page()
        
        print("--- Testing Customer UI ---")
        page.goto('http://localhost:5000/customer/home.html')
        page.wait_for_load_state('networkidle')
        
        # Test Nasi Lemak (Food)
        page.click('text="Nasi Lemak Biasa"')
        page.wait_for_selector('#itemModal', state='visible')
        print("Nasi Lemak Placeholder:", page.locator('#itemModalNotes').get_attribute('placeholder'))
        page.click('button[data-bs-dismiss="modal"]')
        page.wait_for_selector('#itemModal', state='hidden')
        
        # Test Burger
        page.click('text="Classic Beef Burger"')
        page.wait_for_selector('#itemModal', state='visible')
        print("Burger Placeholder:", page.locator('#itemModalNotes').get_attribute('placeholder'))
        print("Food Requests container display for Burger:", page.locator('#foodQuickRequests').get_attribute('class'))
        page.click('button[data-bs-dismiss="modal"]')
        page.wait_for_selector('#itemModal', state='hidden')
        
        print("\n--- Testing Vendor UI ---")
        # Login as vendor
        page.goto('http://localhost:5000/vendor/login.html')
        page.fill('#username', 'vendor')
        page.fill('#password', 'demo')
        page.click('button[type="submit"]')
        page.wait_for_url('**/vendor/dashboard.html')
        
        # Go to menu
        page.goto('http://localhost:5000/vendor/menu.html')
        page.wait_for_load_state('networkidle')
        
        # Click Edit on Nasi Lemak Ayam Berempah
        page.click('tr:has-text("Nasi Lemak Ayam Berempah") .edit-item-btn')
        page.wait_for_selector('#addItemModal', state='visible')
        
        cat_val = page.locator('#itemCategory').input_value()
        print("Category value in Edit modal (should be empty):", f"'{cat_val}'")
        
        # Save it without changing
        page.click('#addItemForm button[type="submit"]')
        page.wait_for_selector('#addItemModal', state='hidden')
        page.wait_for_load_state('networkidle')
        
        print("Done.")
        browser.close()

if __name__ == '__main__':
    run()
