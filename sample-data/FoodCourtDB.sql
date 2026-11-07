--
-- PostgreSQL database dump
--

\restrict qijUZSjZBaSjXQjCl8kHW8GlVVgJi01cjMR7BPAAasaMc0ezffVBxKAqdYnEO72

-- Dumped from database version 18.6
-- Dumped by pg_dump version 18.6

SET statement_timeout = 0;
SET lock_timeout = 0;
SET idle_in_transaction_session_timeout = 0;
SET transaction_timeout = 0;
SET client_encoding = 'UTF8';
SET standard_conforming_strings = on;
SELECT pg_catalog.set_config('search_path', '', false);
SET check_function_bodies = false;
SET xmloption = content;
SET client_min_messages = warning;
SET row_security = off;

ALTER TABLE IF EXISTS ONLY public."Vendors" DROP CONSTRAINT IF EXISTS "FK_Vendors_SystemUsers_UserId";
ALTER TABLE IF EXISTS ONLY public."VendorOrders" DROP CONSTRAINT IF EXISTS "FK_VendorOrders_Vendors_VendorId";
ALTER TABLE IF EXISTS ONLY public."VendorOrders" DROP CONSTRAINT IF EXISTS "FK_VendorOrders_Orders_OrderId";
ALTER TABLE IF EXISTS ONLY public."PasswordResetTokens" DROP CONSTRAINT IF EXISTS "FK_PasswordResetTokens_SystemUsers_UserId";
ALTER TABLE IF EXISTS ONLY public."Orders" DROP CONSTRAINT IF EXISTS "FK_Orders_Tables_TableId";
ALTER TABLE IF EXISTS ONLY public."Orders" DROP CONSTRAINT IF EXISTS "FK_Orders_SystemUsers_CustomerId";
ALTER TABLE IF EXISTS ONLY public."OrderItems" DROP CONSTRAINT IF EXISTS "FK_OrderItems_VendorOrders_VendorOrderId";
ALTER TABLE IF EXISTS ONLY public."OrderItems" DROP CONSTRAINT IF EXISTS "FK_OrderItems_MenuItems_MenuItemId";
ALTER TABLE IF EXISTS ONLY public."ModifierSections" DROP CONSTRAINT IF EXISTS "FK_ModifierSections_MenuItems_MenuItemId";
ALTER TABLE IF EXISTS ONLY public."ModifierOptions" DROP CONSTRAINT IF EXISTS "FK_ModifierOptions_ModifierSections_ModifierSectionId";
ALTER TABLE IF EXISTS ONLY public."MenuItems" DROP CONSTRAINT IF EXISTS "FK_MenuItems_Vendors_VendorId";
ALTER TABLE IF EXISTS ONLY public."AssociationRules" DROP CONSTRAINT IF EXISTS "FK_AssociationRules_MenuItems_ConsequentItemId";
ALTER TABLE IF EXISTS ONLY public."AssociationRules" DROP CONSTRAINT IF EXISTS "FK_AssociationRules_MenuItems_AntecedentItemId";
DROP INDEX IF EXISTS public."IX_Vendors_UserId";
DROP INDEX IF EXISTS public."IX_VendorOrders_VendorId";
DROP INDEX IF EXISTS public."IX_VendorOrders_OrderId_VendorId";
DROP INDEX IF EXISTS public."IX_Tables_TableNumber";
DROP INDEX IF EXISTS public."IX_SystemUsers_Username";
DROP INDEX IF EXISTS public."IX_SystemUsers_Email";
DROP INDEX IF EXISTS public."IX_PasswordResetTokens_UserId";
DROP INDEX IF EXISTS public."IX_PasswordResetTokens_TokenHash";
DROP INDEX IF EXISTS public."IX_Orders_TableId";
DROP INDEX IF EXISTS public."IX_Orders_CustomerId";
DROP INDEX IF EXISTS public."IX_OrderItems_VendorOrderId";
DROP INDEX IF EXISTS public."IX_OrderItems_MenuItemId";
DROP INDEX IF EXISTS public."IX_ModifierSections_MenuItemId";
DROP INDEX IF EXISTS public."IX_ModifierOptions_ModifierSectionId";
DROP INDEX IF EXISTS public."IX_MenuItems_VendorId";
DROP INDEX IF EXISTS public."IX_AssociationRules_ConsequentItemId";
DROP INDEX IF EXISTS public."IX_AssociationRules_AntecedentItemId_ConsequentItemId";
ALTER TABLE IF EXISTS ONLY public."__EFMigrationsHistory" DROP CONSTRAINT IF EXISTS "PK___EFMigrationsHistory";
ALTER TABLE IF EXISTS ONLY public."Vendors" DROP CONSTRAINT IF EXISTS "PK_Vendors";
ALTER TABLE IF EXISTS ONLY public."VendorOrders" DROP CONSTRAINT IF EXISTS "PK_VendorOrders";
ALTER TABLE IF EXISTS ONLY public."Tables" DROP CONSTRAINT IF EXISTS "PK_Tables";
ALTER TABLE IF EXISTS ONLY public."SystemUsers" DROP CONSTRAINT IF EXISTS "PK_SystemUsers";
ALTER TABLE IF EXISTS ONLY public."PasswordResetTokens" DROP CONSTRAINT IF EXISTS "PK_PasswordResetTokens";
ALTER TABLE IF EXISTS ONLY public."Orders" DROP CONSTRAINT IF EXISTS "PK_Orders";
ALTER TABLE IF EXISTS ONLY public."OrderItems" DROP CONSTRAINT IF EXISTS "PK_OrderItems";
ALTER TABLE IF EXISTS ONLY public."ModifierSections" DROP CONSTRAINT IF EXISTS "PK_ModifierSections";
ALTER TABLE IF EXISTS ONLY public."ModifierOptions" DROP CONSTRAINT IF EXISTS "PK_ModifierOptions";
ALTER TABLE IF EXISTS ONLY public."MenuItems" DROP CONSTRAINT IF EXISTS "PK_MenuItems";
ALTER TABLE IF EXISTS ONLY public."AssociationRules" DROP CONSTRAINT IF EXISTS "PK_AssociationRules";
DROP TABLE IF EXISTS public."__EFMigrationsHistory";
DROP TABLE IF EXISTS public."Vendors";
DROP TABLE IF EXISTS public."VendorOrders";
DROP TABLE IF EXISTS public."Tables";
DROP TABLE IF EXISTS public."SystemUsers";
DROP TABLE IF EXISTS public."PasswordResetTokens";
DROP TABLE IF EXISTS public."Orders";
DROP TABLE IF EXISTS public."OrderItems";
DROP TABLE IF EXISTS public."ModifierSections";
DROP TABLE IF EXISTS public."ModifierOptions";
DROP TABLE IF EXISTS public."MenuItems";
DROP TABLE IF EXISTS public."AssociationRules";
SET default_tablespace = '';

SET default_table_access_method = heap;

--
-- Name: AssociationRules; Type: TABLE; Schema: public; Owner: -
--

CREATE TABLE public."AssociationRules" (
    "RuleId" integer NOT NULL,
    "AntecedentItemId" integer NOT NULL,
    "ConsequentItemId" integer NOT NULL,
    "Support" numeric(5,4) NOT NULL,
    "Confidence" numeric(5,4) NOT NULL,
    "Lift" numeric(5,4) NOT NULL,
    "UpdatedAt" timestamp with time zone NOT NULL
);


--
-- Name: AssociationRules_RuleId_seq; Type: SEQUENCE; Schema: public; Owner: -
--

ALTER TABLE public."AssociationRules" ALTER COLUMN "RuleId" ADD GENERATED BY DEFAULT AS IDENTITY (
    SEQUENCE NAME public."AssociationRules_RuleId_seq"
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1
);


--
-- Name: MenuItems; Type: TABLE; Schema: public; Owner: -
--

CREATE TABLE public."MenuItems" (
    "MenuItemId" integer NOT NULL,
    "VendorId" integer NOT NULL,
    "Name" text NOT NULL,
    "Description" text,
    "Price" numeric(10,2) NOT NULL,
    "ImageUrl" text,
    "IsAvailable" boolean NOT NULL,
    "StockQuantity" integer NOT NULL,
    "Category" text DEFAULT ''::text NOT NULL
);


--
-- Name: MenuItems_MenuItemId_seq; Type: SEQUENCE; Schema: public; Owner: -
--

ALTER TABLE public."MenuItems" ALTER COLUMN "MenuItemId" ADD GENERATED BY DEFAULT AS IDENTITY (
    SEQUENCE NAME public."MenuItems_MenuItemId_seq"
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1
);


--
-- Name: ModifierOptions; Type: TABLE; Schema: public; Owner: -
--

CREATE TABLE public."ModifierOptions" (
    "Id" integer NOT NULL,
    "ModifierSectionId" integer NOT NULL,
    "Name" text NOT NULL
);


--
-- Name: ModifierOptions_Id_seq; Type: SEQUENCE; Schema: public; Owner: -
--

ALTER TABLE public."ModifierOptions" ALTER COLUMN "Id" ADD GENERATED BY DEFAULT AS IDENTITY (
    SEQUENCE NAME public."ModifierOptions_Id_seq"
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1
);


--
-- Name: ModifierSections; Type: TABLE; Schema: public; Owner: -
--

CREATE TABLE public."ModifierSections" (
    "Id" integer NOT NULL,
    "MenuItemId" integer NOT NULL,
    "Name" text NOT NULL
);


--
-- Name: ModifierSections_Id_seq; Type: SEQUENCE; Schema: public; Owner: -
--

ALTER TABLE public."ModifierSections" ALTER COLUMN "Id" ADD GENERATED BY DEFAULT AS IDENTITY (
    SEQUENCE NAME public."ModifierSections_Id_seq"
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1
);


--
-- Name: OrderItems; Type: TABLE; Schema: public; Owner: -
--

CREATE TABLE public."OrderItems" (
    "OrderItemId" integer NOT NULL,
    "VendorOrderId" integer NOT NULL,
    "MenuItemId" integer NOT NULL,
    "Quantity" integer NOT NULL,
    "UnitPrice" numeric(10,2) NOT NULL,
    "Subtotal" numeric(10,2) NOT NULL,
    "Customizations" text,
    "Notes" text
);


--
-- Name: OrderItems_OrderItemId_seq; Type: SEQUENCE; Schema: public; Owner: -
--

ALTER TABLE public."OrderItems" ALTER COLUMN "OrderItemId" ADD GENERATED BY DEFAULT AS IDENTITY (
    SEQUENCE NAME public."OrderItems_OrderItemId_seq"
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1
);


--
-- Name: Orders; Type: TABLE; Schema: public; Owner: -
--

CREATE TABLE public."Orders" (
    "OrderId" integer NOT NULL,
    "TableId" integer NOT NULL,
    "TotalAmount" numeric(10,2) NOT NULL,
    "PaymentStatus" text NOT NULL,
    "ToyyibPayBillCode" text,
    "CreatedAt" timestamp with time zone NOT NULL,
    "PaymentMethod" text DEFAULT ''::text NOT NULL,
    "CustomerId" integer
);


--
-- Name: Orders_OrderId_seq; Type: SEQUENCE; Schema: public; Owner: -
--

ALTER TABLE public."Orders" ALTER COLUMN "OrderId" ADD GENERATED BY DEFAULT AS IDENTITY (
    SEQUENCE NAME public."Orders_OrderId_seq"
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1
);


--
-- Name: PasswordResetTokens; Type: TABLE; Schema: public; Owner: -
--

CREATE TABLE public."PasswordResetTokens" (
    "TokenId" integer NOT NULL,
    "UserId" integer NOT NULL,
    "TokenHash" text NOT NULL,
    "ExpiresAt" timestamp with time zone NOT NULL,
    "CreatedAt" timestamp with time zone NOT NULL,
    "UsedAt" timestamp with time zone
);


--
-- Name: PasswordResetTokens_TokenId_seq; Type: SEQUENCE; Schema: public; Owner: -
--

ALTER TABLE public."PasswordResetTokens" ALTER COLUMN "TokenId" ADD GENERATED BY DEFAULT AS IDENTITY (
    SEQUENCE NAME public."PasswordResetTokens_TokenId_seq"
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1
);


--
-- Name: SystemUsers; Type: TABLE; Schema: public; Owner: -
--

CREATE TABLE public."SystemUsers" (
    "UserId" integer NOT NULL,
    "Username" text NOT NULL,
    "PasswordHash" text NOT NULL,
    "Role" text NOT NULL,
    "CreatedAt" timestamp with time zone NOT NULL,
    "Email" text
);


--
-- Name: SystemUsers_UserId_seq; Type: SEQUENCE; Schema: public; Owner: -
--

ALTER TABLE public."SystemUsers" ALTER COLUMN "UserId" ADD GENERATED BY DEFAULT AS IDENTITY (
    SEQUENCE NAME public."SystemUsers_UserId_seq"
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1
);


--
-- Name: Tables; Type: TABLE; Schema: public; Owner: -
--

CREATE TABLE public."Tables" (
    "TableId" integer NOT NULL,
    "TableNumber" text NOT NULL,
    "QRCodeImage" text,
    "IsActive" boolean DEFAULT false NOT NULL
);


--
-- Name: Tables_TableId_seq; Type: SEQUENCE; Schema: public; Owner: -
--

ALTER TABLE public."Tables" ALTER COLUMN "TableId" ADD GENERATED BY DEFAULT AS IDENTITY (
    SEQUENCE NAME public."Tables_TableId_seq"
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1
);


--
-- Name: VendorOrders; Type: TABLE; Schema: public; Owner: -
--

CREATE TABLE public."VendorOrders" (
    "VendorOrderId" integer NOT NULL,
    "OrderId" integer NOT NULL,
    "VendorId" integer NOT NULL,
    "VendorTotal" numeric(10,2) NOT NULL,
    "Status" text NOT NULL
);


--
-- Name: VendorOrders_VendorOrderId_seq; Type: SEQUENCE; Schema: public; Owner: -
--

ALTER TABLE public."VendorOrders" ALTER COLUMN "VendorOrderId" ADD GENERATED BY DEFAULT AS IDENTITY (
    SEQUENCE NAME public."VendorOrders_VendorOrderId_seq"
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1
);


--
-- Name: Vendors; Type: TABLE; Schema: public; Owner: -
--

CREATE TABLE public."Vendors" (
    "VendorId" integer NOT NULL,
    "UserId" integer NOT NULL,
    "VendorName" text NOT NULL,
    "Description" text,
    "IsActive" boolean NOT NULL
);


--
-- Name: Vendors_VendorId_seq; Type: SEQUENCE; Schema: public; Owner: -
--

ALTER TABLE public."Vendors" ALTER COLUMN "VendorId" ADD GENERATED BY DEFAULT AS IDENTITY (
    SEQUENCE NAME public."Vendors_VendorId_seq"
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1
);


--
-- Name: __EFMigrationsHistory; Type: TABLE; Schema: public; Owner: -
--

CREATE TABLE public."__EFMigrationsHistory" (
    "MigrationId" character varying(150) NOT NULL,
    "ProductVersion" character varying(32) NOT NULL
);


--
-- Data for Name: AssociationRules; Type: TABLE DATA; Schema: public; Owner: -
--

COPY public."AssociationRules" ("RuleId", "AntecedentItemId", "ConsequentItemId", "Support", "Confidence", "Lift", "UpdatedAt") FROM stdin;
16	1	41	0.1000	0.4000	4.0000	2026-11-02 00:25:48.9057+08
17	41	1	0.1000	1.0000	4.0000	2026-11-02 00:25:48.9057+08
18	1	46	0.2000	0.8000	1.7778	2026-11-02 00:25:48.9057+08
19	46	1	0.2000	0.4444	1.7778	2026-11-02 00:25:48.9057+08
20	49	6	0.1000	0.6667	6.6667	2026-11-02 00:25:48.9057+08
21	6	49	0.1000	1.0000	6.6667	2026-11-02 00:25:48.9057+08
22	7	47	0.1000	1.0000	5.0000	2026-11-02 00:25:48.9057+08
23	47	7	0.1000	0.5000	5.0000	2026-11-02 00:25:48.9057+08
24	48	11	0.1500	1.0000	6.6667	2026-11-02 00:25:48.9057+08
25	11	48	0.1500	1.0000	6.6667	2026-11-02 00:25:48.9057+08
26	16	46	0.1000	1.0000	2.2222	2026-11-02 00:25:48.9057+08
27	46	16	0.1000	0.2222	2.2222	2026-11-02 00:25:48.9057+08
28	21	46	0.0500	1.0000	2.2222	2026-11-02 00:25:48.9057+08
29	22	46	0.0500	1.0000	2.2222	2026-11-02 00:25:48.9057+08
30	26	46	0.0500	1.0000	2.2222	2026-11-02 00:25:48.9057+08
31	34	31	0.0500	1.0000	9.9999	2026-11-02 00:25:48.9057+08
32	31	34	0.0500	0.5000	9.9999	2026-11-02 00:25:48.9057+08
33	31	47	0.1000	1.0000	5.0000	2026-11-02 00:25:48.9057+08
34	47	31	0.1000	0.5000	5.0000	2026-11-02 00:25:48.9057+08
35	34	47	0.0500	1.0000	5.0000	2026-11-02 00:25:48.9057+08
36	47	34	0.0500	0.2500	5.0000	2026-11-02 00:25:48.9057+08
37	49	36	0.0500	0.3333	6.6667	2026-11-02 00:25:48.9057+08
38	36	49	0.0500	1.0000	6.6667	2026-11-02 00:25:48.9057+08
39	41	46	0.0500	0.5000	1.1111	2026-11-02 00:25:48.9057+08
\.


--
-- Data for Name: MenuItems; Type: TABLE DATA; Schema: public; Owner: -
--

COPY public."MenuItems" ("MenuItemId", "VendorId", "Name", "Description", "Price", "ImageUrl", "IsAvailable", "StockQuantity", "Category") FROM stdin;
54	12	Nasi Lemak	\N	10.00	/images/menu/e1651e2f-0fe8-4bf1-a61f-19a6874fd431.jpg	f	0	
1	1	Nasi Lemak Ayam Berempah	Fragrant coconut rice with spiced crispy fried chicken, sambal, egg, and anchovies.	12.50	/images/menu/nasi-lemak-ayam-berempah.jpg	t	50	Main
2	1	Nasi Lemak Sambal Sotong	Fragrant coconut rice served with spicy tender squid sambal and condiments.	13.00	/images/menu/nasi-lemak-sambal-sotong.jpg	t	40	Main
3	1	Nasi Lemak Biasa	Traditional coconut milk rice with boiled egg, cucumber, fried anchovies, and sambal.	5.50	/images/menu/nasi-lemak-biasa.jpg	t	80	Main
4	1	Rendang Daging Tok	Slow-cooked Perak-style tender beef cooked in rich coconut and aromatic herbs.	14.00	/images/menu/rendang-daging-tok.jpg	t	35	Main
5	1	Telur Mata (Fried Egg)	Crispy edge sunny-side-up fried egg with golden runny yolk.	1.50	/images/menu/telur-mata-fried-egg.jpg	t	100	Side
6	2	Hainanese Steamed Chicken Rice	Tender poached chicken served over fragrant chicken oil rice with chili and ginger dip.	9.50	/images/menu/hainanese-steamed-chicken-rice.jpg	t	60	Main
7	2	Roasted Chicken Rice	Crispy-skin roasted chicken served over aromatic chicken rice and savory soy sauce.	9.50	/images/menu/roasted-chicken-rice.jpg	t	60	Main
8	2	Chicken Rice Combo Set	Generous duo of steamed and roasted chicken, braised egg, and seasoned bean sprouts.	13.50	/images/menu/chicken-rice-combo-set.jpg	t	45	Main
9	2	Ipoh Bean Sprouts Chicken	Plump poached chicken thigh served over crunchy Ipoh bean sprouts in fragrant soy oil.	11.00	/images/menu/ipoh-bean-sprouts-chicken.jpg	t	40	Main
10	2	Braised Hard-Boiled Egg	Egg slow-simmered in master herbal soy broth.	1.50	/images/menu/braised-hard-boiled-egg.jpg	t	100	Side
11	3	Penang Duck Egg Char Kway Teow	Flat rice noodles stir-fried in intense wok hei with rich duck egg, prawns, lap cheong, and chives.	10.50	/images/menu/penang-duck-egg-char-kway-teow.jpg	t	50	Main
12	3	Classic Chicken Egg Char Kway Teow	Traditional street-style stir-fried kway teow with fresh chicken egg, bean sprouts, and dark soy.	9.00	/images/menu/classic-chicken-egg-char-kway-teow.jpg	t	60	Main
13	3	Seafood Fried Mee Hoon	Rice vermicelli stir-fried with fresh prawns, fish cakes, shredded cabbage, and spicy wok seasonings.	10.00	/images/menu/seafood-fried-mee-hoon.jpg	t	40	Main
14	3	Penang Cucur Udang	Crispy deep-fried prawn fritters served with sweet and spicy peanut sesame dip.	6.00	/images/menu/penang-cucur-udang.jpg	t	50	Side
15	3	Loh Bak (5 pcs)	Five-spice minced chicken rolls wrapped in crispy bean curd skin with chili dip.	8.00	/images/menu/loh-bak-5-pcs.jpg	t	40	Side
16	4	Nyonya Curry Laksa	Rich coconut curry noodle soup with shredded chicken, tofu puffs, bean sprouts, and spicy sambal.	9.50	/images/menu/nyonya-curry-laksa.jpg	t	50	Main
17	4	Penang Asam Laksa	Tangy, spicy mackerel fish broth with thick rice noodles, fresh mint, cucumber, and sweet prawn paste.	9.50	/images/menu/penang-asam-laksa.jpg	t	50	Main
18	4	Prawn Noodle Soup (Har Mee)	Flavorful prawn and pork bone broth served with yellow noodles, prawns, egg, and kangkung.	10.50	/images/menu/prawn-noodle-soup-har-mee.jpg	t	45	Main
19	4	Ipoh Shredded Chicken Hor Fun	Silky flat rice noodles in light chicken prawn broth topped with tender chicken and chives.	9.00	/images/menu/ipoh-shredded-chicken-hor-fun.jpg	t	50	Main
20	4	Fried Fish Cake (2 pcs)	Handmade bouncy fish cakes fried golden brown, sliced and served with sweet chili sauce.	4.50	/images/menu/fried-fish-cake-2-pcs.jpg	t	80	Side
21	5	Roti Canai (2 pcs)	Two flaky, crispy on the outside, fluffy on the inside flatbreads served with dhal and curry.	4.00	/images/menu/roti-canai-2-pcs.jpg	t	100	Main
22	5	Roti Telur	Freshly stretched dough folded with egg and onions, toasted crisp on the flat grill.	3.50	/images/menu/roti-telur.jpg	t	80	Main
23	5	Roti Bom	Thicker, spiral-layered roti toasted with margarine and sugar, crispy sweet and savory.	4.50	/images/menu/roti-bom.jpg	t	60	Main
24	5	Murtabak Ayam	Pan-fried flatbread stuffed generously with minced spiced chicken, egg, and sweet pickled onions.	9.00	/images/menu/murtabak-ayam.jpg	t	40	Main
25	5	Vadai (2 pcs)	Crispy spiced lentil fritters seasoned with fresh curry leaves, onions, and green chilies.	3.00	/images/menu/vadai-2-pcs.jpg	t	70	Side
26	6	Satay Ayam (10 sticks)	Tender skewered chicken marinated in lemongrass and turmeric, charcoal-grilled to perfection.	14.00	/images/menu/satay-ayam-10-sticks.jpg	t	50	Main
27	6	Satay Daging (10 sticks)	Juicy marinated beef skewers charcoal-grilled with a hint of smoky char, served with peanut sauce.	16.00	/images/menu/satay-daging-10-sticks.jpg	t	40	Main
28	6	Satay Kambing (10 sticks)	Aromatic spiced lamb skewers grilled over glowing charcoal embers.	18.00	/images/menu/satay-kambing-10-sticks.jpg	t	30	Main
29	6	Nasi Impit (Ketupat)	Traditional compressed rice cubes, ideal for dipping into rich peanut gravy.	2.50	/images/menu/nasi-impit-ketupat.jpg	t	90	Side
30	6	Extra Kuah Kacang (Peanut Sauce)	Warm bowl of rich, chunky roasted peanut sauce cooked with dried chilies and tamarind.	2.00	/images/menu/extra-kuah-kacang-peanut-sauce.jpg	t	100	Side
32	7	Grilled Lamb Chop	Two char-grilled succulent lamb shoulder chops served with mint brown sauce and mashed potatoes.	24.00	/images/menu/grilled-lamb-chop.jpg	t	25	Main
33	7	Fish and Chips	Crispy beer-battered dory fillet served piping hot with tartar sauce, lemon wedge, and crinkle-cut fries.	15.50	/images/menu/fish-and-chips.jpg	t	35	Main
31	7	Chicken Chop with Black Pepper Sauce	Crispy golden fried chicken thigh smothered in peppery brown gravy with coleslaw and fries.	16.50	/images/menu/chicken-chop-with-black-pepper-sauce.jpg	t	39	Main
34	7	Cheesy French Fries	Golden crinkle-cut potato fries generously drizzled with melted cheddar cheese sauce.	6.50	/images/menu/cheesy-french-fries.jpg	t	59	Side
35	7	Garlic Bread (3 pcs)	Toasted baguette slices brushed with fragrant garlic parsley butter.	4.50	/images/menu/garlic-bread-3-pcs.jpg	t	70	Side
36	8	Sizzling Yee Mee with Egg	Crispy egg noodles on a scorching cast-iron plate with savory mushroom chicken gravy and fresh egg.	9.50	/images/menu/sizzling-yee-mee-with-egg.jpg	t	50	Main
37	8	Sizzling Chicken Rice	Steamed white rice served on a hot sizzling plate with sliced chicken, mushrooms, and brown gravy.	10.00	/images/menu/sizzling-chicken-rice.jpg	t	45	Main
38	8	Claypot Chicken Rice	Traditional rice slow-cooked in claypot over fire with marinated chicken, salted fish, and Chinese sausage.	11.50	/images/menu/claypot-chicken-rice.jpg	t	40	Main
39	8	Claypot Lou Shu Fun	Silver needle noodles simmered in dark savory broth with minced chicken, raw egg, and crispy pork lard.	9.50	/images/menu/claypot-lou-shu-fun.jpg	t	50	Main
40	8	Herbal Chicken Soup with Rice	Double-boiled nourishing herbal chicken broth with red dates and wolfberries, served with white rice.	12.00	/images/menu/herbal-chicken-soup-with-rice.jpg	t	35	Main
41	9	Traditional Cendol Special	Classic shaved ice with fragrant green pandan rice jelly noodles, red beans, fresh coconut milk, and Gula Melaka.	5.50	/images/menu/traditional-cendol-special.jpg	t	80	Dessert
42	9	Ais Kacang (ABC)	Mountain of finely shaved ice drenched in rose syrup, sarsi, evaporated milk, sweet corn, red beans, and cincau.	6.50	/images/menu/ais-kacang-abc.jpg	t	70	Dessert
43	9	Mango Snow Ice	Fluffy milk snow ice topped with sweet fresh mango cubes, mango puree, and popping boba pearls.	8.50	/images/menu/mango-snow-ice.jpg	t	50	Dessert
44	9	Bubur Cha Cha (Warm)	Comforting warm coconut dessert soup with sweet potato cubes, yam, sago pearls, and pandan fragrance.	5.00	/images/menu/bubur-cha-cha-warm.jpg	t	60	Dessert
45	9	Leng Chee Kang (Iced)	Refreshing herbal dessert soup with lotus seeds, longan, white fungus, malva nut, and barley.	5.50	/images/menu/leng-chee-kang-iced.jpg	t	65	Dessert
46	10	Teh Tarik (Iced)	Famous Malaysian pulled milk tea, perfectly frothed and chilled over ice cubes.	2.80	/images/menu/teh-tarik-iced.jpg	t	100	Beverage
47	10	Iced Milo (Milo Peng)	Rich, chocolate malt drink blended cold with condensed milk and ice.	3.50	/images/menu/iced-milo-milo-peng.jpg	t	100	Beverage
48	10	Kopi O Ice	Traditional dark roast Nanyang coffee served iced without milk, rich and aromatic.	2.60	/images/menu/kopi-o-ice.jpg	t	100	Beverage
49	10	Fresh Calamansi Lime Juice	Freshly squeezed calamansi limes with wild honey and salted plum over crushed ice.	3.80	/images/menu/fresh-calamansi-lime-juice.jpg	t	100	Beverage
50	10	Homemade Iced Barley	Slow-boiled pearl barley infused with fresh pandan leaves, served lightly sweetened over ice.	2.50	/images/menu/homemade-iced-barley.jpg	t	100	Beverage
52	11	Nasi Lemak Biasa	Standard nasi lemak with egg and sambal.	5.00	https://images.unsplash.com/photo-1598514982205-f36b96d1e8d4?w=300&q=80	t	100	Main
51	11	Nasi Lemak Ayam Berempah	Fragrant coconut rice with spiced fried chicken.	12.00	/images/menu/nasi-lemak-ayam-berempah.jpg	t	50	Main
53	11	Teh Tarik	Pulled milk tea.	2.50	/images/menu/teh-tarik.jpg	t	999	Main
\.


--
-- Data for Name: ModifierOptions; Type: TABLE DATA; Schema: public; Owner: -
--

COPY public."ModifierOptions" ("Id", "ModifierSectionId", "Name") FROM stdin;
63	22	no
64	22	yes
1	1	Normal Sambal
2	1	Extra Spicy Sambal
3	1	Mild / Less Spicy Sambal
4	2	Standard Coconut Rice
5	2	Extra Coconut Rice
6	2	Less Rice
7	3	Standard Chili & Ginger
8	3	Chili on the Side
9	3	Extra Chili Paste
10	4	Regular Cut (Chef's Choice)
11	4	Chicken Breast (Lean)
12	4	Chicken Thigh (Juicy)
13	5	Medium Spicy
14	5	Extra Spicy
15	5	Non-Spicy (White / No Chili)
16	6	With Fresh Cockles
17	6	No Cockles (Kerang)
18	6	Extra Cockles
19	7	Yellow Mee + Mee Hoon (Mixed)
20	7	Yellow Mee Only
21	7	Mee Hoon (Rice Vermicelli) Only
22	8	Standard Sweet Prawn Paste
23	8	Extra Prawn Paste
24	8	No Prawn Paste
25	9	Dhal Curry (Lentil)
26	9	Fish Curry Gravy
27	9	Curry Campur (Dhal + Sambal + Fish Curry)
28	10	Dhal Curry (Lentil)
29	10	Fish Curry Gravy
30	10	Curry Campur (Dhal + Sambal + Fish Curry)
31	11	Standard Sweet Peanut Gravy
32	11	Peanut Gravy with Extra Sambal
33	11	Mild / Less Spicy Peanut Gravy
34	12	Standard Cucumber & Onion
35	12	Extra Cucumber & Onion
36	12	No Onion (Cucumber Only)
37	13	Crispy French Fries + Coleslaw
38	13	Mashed Potato + Coleslaw
39	13	Double Fries (No Coleslaw)
40	14	Drizzled Over Fries
41	14	Cheese Dip on the Side
42	14	Extra Cheese Sauce
43	15	Half-Cooked Soft Egg
44	15	Fully Cooked Egg
45	15	Double Egg (+1 Extra)
46	16	With Sliced Chili Padi in Soy Sauce
47	16	Extra Chili Padi
48	16	No Chili Padi
49	17	Normal Sweetness
50	17	Less Sweet (Kurang Manis)
51	17	Extra Gula Melaka Syrup
52	18	Standard All Toppings
53	18	Extra Cream Corn
54	18	No Red Beans
55	19	Normal Ice & Sweetness
56	19	Less Sweet & Less Ice (Kurang Manis)
57	19	No Ice (Warm / Panas)
58	20	With Preserved Sour Plum (Asam Boi)
59	20	No Sour Plum (Pure Lime Juice)
60	20	Double Sour Plum (Extra Tangy)
\.


--
-- Data for Name: ModifierSections; Type: TABLE DATA; Schema: public; Owner: -
--

COPY public."ModifierSections" ("Id", "MenuItemId", "Name") FROM stdin;
22	54	sambar
1	1	Spiciness Level
2	2	Rice Portion
3	6	Chili Sauce Serving
4	7	Chicken Cut Preference
5	11	Spiciness & Wok Hei
6	12	Cockles Preparation
7	16	Noodle Selection
8	17	Prawn Paste (Hae Ko)
9	21	Curry & Gravy Choice
10	22	Curry & Gravy Choice
11	26	Peanut Gravy (Kuah Kacang)
12	27	Cucumber & Onion Condiments
13	31	Side Dish Choice
14	34	Cheese Sauce Serving
15	36	Egg Doneness
16	39	Chili Padi Condiment
17	41	Gula Melaka Sweetness
18	42	Sweet Corn & Red Bean Topping
19	46	Ice & Sweetness Level
20	49	Asam Boi (Sour Plum)
\.


--
-- Data for Name: OrderItems; Type: TABLE DATA; Schema: public; Owner: -
--

COPY public."OrderItems" ("OrderItemId", "VendorOrderId", "MenuItemId", "Quantity", "UnitPrice", "Subtotal", "Customizations", "Notes") FROM stdin;
43	42	54	10	10.00	100.00		
47	45	1	1	12.50	12.50	\N	\N
48	45	5	1	1.50	1.50	\N	\N
49	46	6	1	9.50	9.50	\N	\N
50	47	46	1	2.80	2.80	\N	\N
51	48	11	1	10.50	10.50	\N	\N
52	48	14	1	6.00	6.00	\N	\N
53	49	21	2	4.00	8.00	\N	\N
54	49	25	1	3.00	3.00	\N	\N
55	50	48	1	2.60	2.60	\N	\N
56	51	16	1	9.50	9.50	\N	\N
57	51	20	1	4.50	4.50	\N	\N
58	52	26	1	14.00	14.00	\N	\N
59	52	29	1	2.50	2.50	\N	\N
60	53	46	1	2.80	2.80	\N	\N
61	54	31	1	16.50	16.50	\N	\N
62	54	34	1	6.50	6.50	\N	\N
63	55	36	1	9.50	9.50	\N	\N
64	56	47	1	3.50	3.50	\N	\N
65	57	41	1	5.50	5.50	\N	\N
66	57	42	1	6.50	6.50	\N	\N
67	58	2	1	13.00	13.00	\N	\N
68	59	46	1	2.80	2.80	\N	\N
69	60	7	1	9.50	9.50	\N	\N
70	60	9	1	11.00	11.00	\N	\N
71	61	12	1	9.00	9.00	\N	\N
72	61	15	1	8.00	8.00	\N	\N
73	62	22	1	3.50	3.50	\N	\N
74	62	24	1	9.00	9.00	\N	\N
75	63	46	1	2.80	2.80	\N	\N
76	64	17	1	9.50	9.50	\N	\N
77	64	18	1	10.50	10.50	\N	\N
78	65	27	1	16.00	16.00	\N	\N
79	65	28	1	18.00	18.00	\N	\N
80	66	49	1	3.80	3.80	\N	\N
81	67	32	1	24.00	24.00	\N	\N
82	67	35	1	4.50	4.50	\N	\N
83	68	38	1	11.50	11.50	\N	\N
84	68	40	1	12.00	12.00	\N	\N
85	69	48	1	2.60	2.60	\N	\N
86	70	43	1	8.50	8.50	\N	\N
87	70	44	1	5.00	5.00	\N	\N
88	71	3	2	5.50	11.00	\N	\N
89	71	4	1	14.00	14.00	\N	\N
90	72	8	1	13.50	13.50	\N	\N
91	72	10	1	1.50	1.50	\N	\N
92	73	50	1	2.50	2.50	\N	\N
93	74	13	1	10.00	10.00	\N	\N
94	74	14	1	6.00	6.00	\N	\N
95	75	19	1	9.00	9.00	\N	\N
96	76	46	1	2.80	2.80	\N	\N
97	77	23	1	4.50	4.50	\N	\N
98	77	21	1	4.00	4.00	\N	\N
99	78	33	1	15.50	15.50	\N	\N
100	78	34	1	6.50	6.50	\N	\N
101	79	47	1	3.50	3.50	\N	\N
102	80	37	1	10.00	10.00	\N	\N
103	80	39	1	9.50	9.50	\N	\N
104	81	45	1	5.50	5.50	\N	\N
105	81	41	1	5.50	5.50	\N	\N
106	82	1	1	12.50	12.50	\N	\N
107	83	46	1	2.80	2.80	\N	\N
108	84	6	1	9.50	9.50	\N	\N
109	84	7	1	9.50	9.50	\N	\N
110	85	11	1	10.50	10.50	\N	\N
111	86	49	1	3.80	3.80	\N	\N
112	87	16	1	9.50	9.50	\N	\N
113	88	41	1	5.50	5.50	\N	\N
114	89	21	2	4.00	8.00	\N	\N
115	89	22	1	3.50	3.50	\N	\N
116	90	46	1	2.80	2.80	\N	\N
117	91	26	1	14.00	14.00	\N	\N
118	91	30	1	2.00	2.00	\N	\N
119	92	31	1	16.50	16.50	\N	\N
120	92	35	1	4.50	4.50	\N	\N
121	93	36	1	9.50	9.50	\N	\N
122	93	38	1	11.50	11.50	\N	\N
123	94	48	1	2.60	2.60	\N	\N
124	95	42	1	6.50	6.50	\N	\N
125	95	43	1	8.50	8.50	\N	\N
126	96	2	1	13.00	13.00	\N	\N
127	96	5	1	1.50	1.50	\N	\N
128	97	8	1	13.50	13.50	\N	\N
129	98	46	1	2.80	2.80	\N	\N
130	99	12	1	9.00	9.00	\N	\N
131	99	13	1	10.00	10.00	\N	\N
132	100	17	1	9.50	9.50	\N	\N
133	100	20	1	4.50	4.50	\N	\N
134	101	49	1	3.80	3.80	\N	\N
135	102	24	1	9.00	9.00	\N	\N
136	102	25	1	3.00	3.00	\N	\N
137	103	27	1	16.00	16.00	\N	\N
138	103	29	1	2.50	2.50	\N	\N
139	104	46	1	2.80	2.80	\N	\N
140	105	32	1	24.00	24.00	\N	\N
141	105	34	1	6.50	6.50	\N	\N
142	106	39	1	9.50	9.50	\N	\N
143	106	40	1	12.00	12.00	\N	\N
144	107	44	1	5.00	5.00	\N	\N
145	107	45	1	5.50	5.50	\N	\N
146	108	50	1	2.50	2.50	\N	\N
147	109	3	1	5.50	5.50	\N	\N
148	109	4	1	14.00	14.00	\N	\N
149	110	9	1	11.00	11.00	\N	\N
150	110	10	1	1.50	1.50	\N	\N
151	111	48	1	2.60	2.60	\N	\N
152	112	14	1	6.00	6.00	\N	\N
153	112	15	1	8.00	8.00	\N	\N
154	113	18	1	10.50	10.50	\N	\N
155	113	19	1	9.00	9.00	\N	\N
156	114	23	1	4.50	4.50	\N	\N
157	114	22	1	3.50	3.50	\N	\N
158	115	46	1	2.80	2.80	\N	\N
159	116	28	1	18.00	18.00	\N	\N
160	116	29	1	2.50	2.50	\N	\N
161	116	30	1	2.00	2.00	\N	\N
162	117	33	1	15.50	15.50	\N	\N
163	117	35	1	4.50	4.50	\N	\N
164	118	37	1	10.00	10.00	\N	\N
165	118	38	1	11.50	11.50	\N	\N
166	119	47	1	3.50	3.50	\N	\N
167	120	1	1	12.50	12.50	\N	\N
168	121	6	1	9.50	9.50	\N	\N
169	122	46	1	2.80	2.80	\N	\N
170	123	11	1	10.50	10.50	\N	\N
171	124	16	1	9.50	9.50	\N	\N
172	125	41	1	5.50	5.50	\N	\N
173	126	21	2	4.00	8.00	\N	\N
174	127	48	1	2.60	2.60	\N	\N
175	128	26	1	14.00	14.00	\N	\N
176	128	29	1	2.50	2.50	\N	\N
177	129	31	1	16.50	16.50	\N	\N
178	130	47	1	3.50	3.50	\N	\N
179	131	36	1	9.50	9.50	\N	\N
180	131	40	1	12.00	12.00	\N	\N
181	132	41	1	5.50	5.50	\N	\N
44	43	54	10	10.00	100.00		
182	132	43	1	8.50	8.50	\N	\N
183	133	2	1	13.00	13.00	\N	\N
184	133	4	1	14.00	14.00	\N	\N
185	134	7	1	9.50	9.50	\N	\N
186	134	8	1	13.50	13.50	\N	\N
187	135	46	1	2.80	2.80	\N	\N
188	136	12	1	9.00	9.00	\N	\N
189	136	14	1	6.00	6.00	\N	\N
190	137	17	1	9.50	9.50	\N	\N
191	137	19	1	9.00	9.00	\N	\N
192	138	22	1	3.50	3.50	\N	\N
193	138	25	1	3.00	3.00	\N	\N
194	139	50	1	2.50	2.50	\N	\N
195	140	27	1	16.00	16.00	\N	\N
196	140	28	1	18.00	18.00	\N	\N
197	141	32	1	24.00	24.00	\N	\N
198	141	33	1	15.50	15.50	\N	\N
199	142	46	1	2.80	2.80	\N	\N
200	143	37	1	10.00	10.00	\N	\N
201	143	39	1	9.50	9.50	\N	\N
202	144	42	1	6.50	6.50	\N	\N
203	144	45	1	5.50	5.50	\N	\N
204	145	1	1	12.50	12.50	\N	\N
205	145	3	1	5.50	5.50	\N	\N
206	146	6	1	9.50	9.50	\N	\N
207	146	9	1	11.00	11.00	\N	\N
208	147	48	1	2.60	2.60	\N	\N
209	148	11	1	10.50	10.50	\N	\N
210	148	13	1	10.00	10.00	\N	\N
211	148	15	1	8.00	8.00	\N	\N
212	149	16	1	9.50	9.50	\N	\N
213	149	18	1	10.50	10.50	\N	\N
214	149	20	1	4.50	4.50	\N	\N
215	150	21	1	4.00	4.00	\N	\N
216	150	24	1	9.00	9.00	\N	\N
217	151	26	1	14.00	14.00	\N	\N
218	151	30	1	2.00	2.00	\N	\N
219	152	49	1	3.80	3.80	\N	\N
220	153	31	1	16.50	16.50	\N	\N
221	153	34	1	6.50	6.50	\N	\N
222	153	35	1	4.50	4.50	\N	\N
223	154	36	1	9.50	9.50	\N	\N
224	154	38	1	11.50	11.50	\N	\N
225	155	46	1	2.80	2.80	\N	\N
226	156	41	1	5.50	5.50	\N	\N
227	156	44	1	5.00	5.00	\N	\N
228	157	5	2	1.50	3.00	\N	\N
229	157	2	1	13.00	13.00	\N	\N
230	158	7	1	9.50	9.50	\N	\N
231	158	10	1	1.50	1.50	\N	\N
232	159	47	1	3.50	3.50	\N	\N
233	160	23	1	4.50	4.50	\N	\N
234	161	46	1	2.80	2.80	\N	\N
45	44	34	1	6.50	6.50	Cheese Sauce Serving: Cheese Dip on the Side	
46	44	31	1	16.50	16.50	Side Dish Choice: Crispy French Fries + Coleslaw	
1	1	1	1	12.50	12.50	Spiciness Level: Normal Sambal	Extra crispy crumbs
2	2	46	1	2.80	2.80	Ice & Sweetness Level: Less Sweet & Less Ice (Kurang Manis)	\N
3	3	1	1	12.50	12.50	Spiciness Level: Extra Spicy Sambal	\N
4	4	46	1	2.80	2.80	Ice & Sweetness Level: Normal Ice & Sweetness	\N
5	5	1	1	12.50	12.50	Spiciness Level: Normal Sambal	\N
6	6	41	1	5.50	5.50	Gula Melaka Sweetness: Less Sweet (Kurang Manis)	\N
7	7	46	1	2.80	2.80	Ice & Sweetness Level: Normal Ice & Sweetness	\N
8	8	7	1	9.50	9.50	Chicken Cut Preference: Regular Cut (Chef's Choice)	Chili on the side please
9	9	47	1	3.50	3.50	\N	Less ice please
10	10	6	1	9.50	9.50	Chili Sauce Serving: Standard Chili & Ginger	\N
11	11	49	1	3.80	3.80	Asam Boi (Sour Plum): With Preserved Sour Plum (Asam Boi)	\N
12	12	11	1	10.50	10.50	Spiciness & Wok Hei: Medium Spicy	With fresh cockles please
13	13	48	1	2.60	2.60	\N	\N
14	14	11	1	10.50	10.50	Spiciness & Wok Hei: Extra Spicy	No cockles please
15	15	48	1	2.60	2.60	\N	Less ice, less sweet please
16	16	16	1	9.50	9.50	Noodle Selection: Yellow Mee + Mee Hoon (Mixed)	\N
17	17	46	1	2.80	2.80	Ice & Sweetness Level: Normal Ice & Sweetness	\N
18	18	16	1	9.50	9.50	Noodle Selection: Mee Hoon (Rice Vermicelli) Only	Extra sambal please
19	19	46	1	2.80	2.80	Ice & Sweetness Level: Less Sweet & Less Ice (Kurang Manis)	\N
20	20	21	1	4.00	4.00	Curry & Gravy Choice: Dhal Curry (Lentil)	\N
21	21	46	1	2.80	2.80	Ice & Sweetness Level: Normal Ice & Sweetness	\N
22	22	22	1	3.50	3.50	Curry & Gravy Choice: Fish Curry Gravy	\N
23	23	46	1	2.80	2.80	Ice & Sweetness Level: Normal Ice & Sweetness	\N
24	24	26	1	14.00	14.00	Peanut Gravy (Kuah Kacang): Standard Sweet Peanut Gravy	More cucumber please
25	25	46	1	2.80	2.80	Ice & Sweetness Level: Less Sweet & Less Ice (Kurang Manis)	\N
26	26	31	1	16.50	16.50	Side Dish Choice: Crispy French Fries + Coleslaw	\N
27	27	47	1	3.50	3.50	\N	\N
28	28	31	1	16.50	16.50	Side Dish Choice: Mashed Potato + Coleslaw	\N
29	28	34	1	6.50	6.50	Cheese Sauce Serving: Drizzled Over Fries	\N
30	29	47	1	3.50	3.50	\N	Less ice please
31	30	36	1	9.50	9.50	Egg Doneness: Half-Cooked Soft Egg	\N
32	31	49	1	3.80	3.80	Asam Boi (Sour Plum): With Preserved Sour Plum (Asam Boi)	\N
33	32	6	1	9.50	9.50	Chili Sauce Serving: Standard Chili & Ginger	\N
34	33	49	1	3.80	3.80	Asam Boi (Sour Plum): No Sour Plum (Pure Lime Juice)	\N
35	34	1	1	12.50	12.50	Spiciness Level: Normal Sambal	\N
36	35	46	1	2.80	2.80	Ice & Sweetness Level: Normal Ice & Sweetness	\N
37	36	1	1	12.50	12.50	Spiciness Level: Mild / Less Spicy Sambal	\N
38	37	41	1	5.50	5.50	Gula Melaka Sweetness: Normal Sweetness	\N
39	38	11	1	10.50	10.50	Spiciness & Wok Hei: Medium Spicy	\N
40	39	48	1	2.60	2.60	\N	\N
41	40	7	1	9.50	9.50	Chicken Cut Preference: Chicken Thigh (Juicy)	\N
42	41	47	1	3.50	3.50	\N	\N
\.


--
-- Data for Name: Orders; Type: TABLE DATA; Schema: public; Owner: -
--

COPY public."Orders" ("OrderId", "TableId", "TotalAmount", "PaymentStatus", "ToyyibPayBillCode", "CreatedAt", "PaymentMethod", "CustomerId") FROM stdin;
24	4	12.60	Paid	demo119421	2026-09-02 18:27:00+08	fpx	22
25	3	11.07	Paid	\N	2026-09-02 19:17:00+08	cash	17
21	1	90.00	Paid	p2ml5n8o	2026-11-06 21:53:28.555348+08	fpx	22
26	7	14.85	Paid	demo326647	2026-09-05 17:08:00+08	fpx	15
27	3	13.60	Paid	demo227322	2026-09-05 20:37:00+08	fpx	\N
28	6	12.60	Paid	\N	2026-09-08 12:23:00+08	cash	15
29	6	17.37	Paid	demo580656	2026-09-08 12:43:00+08	fpx	22
30	9	20.70	Paid	\N	2026-09-11 12:26:00+08	cash	16
31	5	11.70	Paid	demo411315	2026-09-11 17:49:00+08	fpx	18
32	1	10.80	Paid	\N	2026-09-14 13:17:00+08	cash	17
33	8	14.22	Paid	demo844888	2026-09-14 17:09:00+08	fpx	12
34	4	20.50	Paid	\N	2026-09-17 12:10:00+08	cash	\N
35	8	17.00	Paid	\N	2026-09-17 17:54:00+08	cash	\N
36	1	13.77	Paid	\N	2026-09-20 12:35:00+08	cash	19
37	10	20.00	Paid	demo944398	2026-09-20 18:28:00+08	fpx	\N
38	1	34.02	Paid	\N	2026-09-23 13:20:00+08	cash	16
39	2	28.50	Paid	\N	2026-09-23 20:55:00+08	cash	\N
40	8	23.49	Paid	demo848292	2026-09-26 12:09:00+08	fpx	13
41	7	12.15	Paid	demo327306	2026-09-26 14:32:00+08	fpx	12
42	9	22.50	Paid	\N	2026-09-28 13:18:00+08	cash	15
43	3	15.75	Paid	demo139652	2026-09-28 14:34:00+08	fpx	15
44	4	16.00	Paid	\N	2026-09-30 09:46:00+08	cash	\N
45	9	11.80	Paid	demo653127	2026-09-30 13:30:00+08	fpx	\N
46	1	7.65	Paid	\N	2026-09-30 13:47:00+08	cash	22
47	10	25.50	Paid	\N	2026-09-30 19:48:00+08	cash	\N
48	2	17.55	Paid	demo698435	2026-10-02 14:09:00+08	fpx	12
49	10	9.90	Paid	demo240416	2026-10-02 14:19:00+08	fpx	16
50	1	13.77	Paid	demo200974	2026-10-02 14:52:00+08	fpx	22
51	5	17.10	Paid	\N	2026-10-05 08:34:00+08	cash	14
52	7	14.30	Paid	demo935466	2026-10-05 12:39:00+08	fpx	\N
53	6	15.00	Paid	demo508206	2026-10-05 20:31:00+08	fpx	\N
54	4	12.87	Paid	demo727350	2026-10-08 08:28:00+08	fpx	15
55	3	14.40	Paid	\N	2026-10-08 09:27:00+08	cash	19
56	5	21.00	Paid	\N	2026-10-11 13:05:00+08	cash	\N
57	4	21.24	Paid	demo651219	2026-10-11 13:41:00+08	fpx	12
58	5	13.50	Paid	demo721448	2026-10-14 12:07:00+08	fpx	18
59	10	13.05	Paid	\N	2026-10-14 13:09:00+08	cash	19
60	5	16.30	Paid	demo804271	2026-10-14 14:16:00+08	fpx	\N
61	5	17.10	Paid	demo995975	2026-10-17 12:30:00+08	fpx	12
62	1	17.80	Paid	demo471172	2026-10-17 20:51:00+08	fpx	\N
63	1	10.80	Paid	demo510484	2026-10-20 13:46:00+08	fpx	18
64	2	21.30	Paid	demo821080	2026-10-20 19:35:00+08	fpx	\N
65	8	27.45	Paid	\N	2026-10-22 12:36:00+08	cash	15
66	5	21.50	Paid	demo272261	2026-10-22 18:24:00+08	fpx	\N
67	9	13.00	Paid	demo342429	2026-10-24 08:10:00+08	fpx	\N
68	7	19.50	Paid	demo156475	2026-10-24 12:49:00+08	fpx	\N
69	9	13.59	Paid	\N	2026-10-24 18:48:00+08	cash	12
70	8	12.60	Paid	\N	2026-10-26 09:07:00+08	cash	17
71	3	17.55	Paid	demo243074	2026-10-26 19:27:00+08	fpx	19
72	8	10.80	Paid	demo751561	2026-10-28 17:12:00+08	fpx	\N
73	8	20.25	Paid	demo809874	2026-10-28 18:49:00+08	fpx	22
74	8	18.00	Paid	\N	2026-10-30 19:54:00+08	cash	17
75	3	25.00	Paid	demo345039	2026-10-30 20:50:00+08	fpx	\N
76	9	22.32	Paid	\N	2026-10-31 19:34:00+08	cash	18
77	3	25.50	Paid	demo877198	2026-10-31 20:13:00+08	fpx	\N
78	10	9.54	Paid	demo850799	2026-11-02 11:10:00+08	fpx	14
79	3	14.85	Paid	\N	2026-11-02 12:52:00+08	cash	22
80	9	18.00	Paid	demo866803	2026-11-02 17:33:00+08	fpx	15
81	2	19.35	Paid	demo966619	2026-11-02 19:16:00+08	fpx	12
82	8	12.60	Paid	demo419818	2026-11-03 09:08:00+08	fpx	14
83	3	24.30	Paid	demo604327	2026-11-03 11:24:00+08	fpx	14
84	1	23.22	Paid	demo287865	2026-11-03 13:29:00+08	fpx	13
85	1	13.50	Paid	demo379915	2026-11-03 17:40:00+08	fpx	17
86	4	18.50	Paid	\N	2026-11-04 08:17:00+08	cash	\N
87	7	8.10	Paid	demo910229	2026-11-04 12:48:00+08	fpx	15
88	10	30.60	Paid	demo701209	2026-11-04 13:10:00+08	fpx	18
89	5	38.07	Paid	demo542759	2026-11-04 13:34:00+08	fpx	16
90	3	19.50	Paid	demo111637	2026-11-05 09:38:00+08	fpx	\N
91	7	10.80	Paid	\N	2026-11-05 12:14:00+08	cash	18
92	3	16.20	Paid	demo705767	2026-11-05 12:32:00+08	fpx	19
93	4	20.79	Paid	demo813742	2026-11-05 12:34:00+08	fpx	13
94	7	28.50	Paid	demo283996	2026-11-06 08:05:00+08	fpx	\N
95	10	22.05	Paid	demo844413	2026-11-06 09:22:00+08	fpx	18
96	10	11.70	Paid	\N	2026-11-06 13:20:00+08	cash	13
97	4	19.80	Paid	demo805008	2026-11-06 19:16:00+08	fpx	\N
98	5	27.50	Paid	\N	2026-11-06 19:30:00+08	cash	\N
99	7	21.42	Paid	\N	2026-11-07 08:26:00+08	cash	22
100	9	9.45	Paid	\N	2026-11-07 12:35:00+08	cash	14
101	3	14.40	Paid	\N	2026-11-07 12:55:00+08	cash	19
102	4	13.05	Paid	\N	2026-11-07 18:34:00+08	cash	19
103	8	6.57	Paid	\N	2026-11-07 19:41:00+08	cash	12
22	1	90.00	Pending	\N	2026-11-06 21:58:20.177676+08	cash	22
23	1	23.00	Pending	\N	2026-11-06 22:02:58.838707+08	cash	\N
1	1	13.77	Paid	\N	2026-11-01 11:30:00+08	fpx	12
2	2	13.77	Paid	\N	2026-11-01 11:42:00+08	cash	13
3	3	20.80	Paid	\N	2026-11-01 11:55:00+08	fpx	\N
4	4	11.70	Paid	\N	2026-11-01 12:05:00+08	fpx	14
5	5	11.97	Paid	\N	2026-11-01 12:15:00+08	cash	15
6	6	13.10	Paid	\N	2026-11-01 12:22:00+08	cash	\N
7	7	11.79	Paid	\N	2026-11-01 12:30:00+08	fpx	16
8	8	11.07	Paid	\N	2026-11-01 12:40:00+08	cash	17
9	9	12.30	Paid	\N	2026-11-01 12:50:00+08	fpx	\N
10	10	6.12	Paid	\N	2026-11-01 13:05:00+08	cash	18
11	1	5.67	Paid	\N	2026-11-01 13:18:00+08	fpx	19
12	2	16.80	Paid	\N	2026-11-01 13:30:00+08	cash	\N
13	3	18.00	Paid	\N	2026-11-01 13:45:00+08	fpx	12
14	4	23.85	Paid	\N	2026-11-01 13:52:00+08	cash	13
15	5	13.30	Paid	\N	2026-11-01 14:00:00+08	fpx	\N
16	6	11.97	Paid	\N	2026-11-01 14:10:00+08	cash	14
17	7	13.77	Paid	\N	2026-11-01 14:18:00+08	fpx	15
18	8	18.00	Paid	\N	2026-11-01 14:25:00+08	cash	\N
19	9	11.79	Paid	\N	2026-11-01 14:35:00+08	fpx	16
20	10	11.70	Paid	\N	2026-11-01 14:42:00+08	cash	17
\.


--
-- Data for Name: PasswordResetTokens; Type: TABLE DATA; Schema: public; Owner: -
--

COPY public."PasswordResetTokens" ("TokenId", "UserId", "TokenHash", "ExpiresAt", "CreatedAt", "UsedAt") FROM stdin;
1	12	52c98bc116d7f65f90fb2f45160dd048be4c701a0f090732307e3b481b9ef3b4	2026-11-07 10:15:10.133928+08	2026-11-07 09:45:10.133946+08	2026-11-07 09:45:10.757195+08
2	12	59f54d8d5d5b5db2bcef9117cce29a02dfad1b26780c831111e4ec9bb8469ddf	2026-11-07 10:15:11.616885+08	2026-11-07 09:45:11.616886+08	2026-11-07 09:45:12.038984+08
3	12	0bdb04627c764b2d7ce7cc90cf5847cc9a0dbe6f9afff90a9f7d3fdd64610d22	2026-11-07 10:17:26.734966+08	2026-11-07 09:47:26.734966+08	\N
\.


--
-- Data for Name: SystemUsers; Type: TABLE DATA; Schema: public; Owner: -
--

COPY public."SystemUsers" ("UserId", "Username", "PasswordHash", "Role", "CreatedAt", "Email") FROM stdin;
21	admin1	$2a$11$KY1ycZLQiNInUFS0BcRHeO5ECdM..jhWH.nWKM37qYlcUpge89gXu	Admin	2026-11-06 21:36:04.267746+08	\N
22	ms_jessie	$2a$11$.0kYcwYMhJm4/wBGgsHbSO5c8PAR1cmzk4n68d3QsAi/2Oteqw7.i	Customer	2026-11-06 21:39:14.451235+08	\N
20	vendor	$2a$11$r/xl5HCUH613MnbuHgsYmeh.DUBLqcgrzRfDQ5rYmWCfEWj8Cg4JC	Vendor	-infinity	\N
23	nasi	$2a$11$jf7O.O8kRp7/d8.hk8jYbu0SNycz.73H.lZCuJ2Y//zg2bfKvZLna	Vendor	2026-11-06 21:40:34.96943+08	\N
1	admin	$2a$11$8h/tSzZQfmk.i/UXSuzMV.bI1KskWeFj59PRrJh/PV9igNqhK21p.	Admin	2026-11-01 10:00:00+08	\N
2	vendor1	$2a$11$8h/tSzZQfmk.i/UXSuzMV.bI1KskWeFj59PRrJh/PV9igNqhK21p.	Vendor	2026-11-01 10:00:00+08	\N
13	customer2	$2a$11$8h/tSzZQfmk.i/UXSuzMV.bI1KskWeFj59PRrJh/PV9igNqhK21p.	Customer	2026-11-01 10:00:00+08	customer2@example.com
14	customer3	$2a$11$8h/tSzZQfmk.i/UXSuzMV.bI1KskWeFj59PRrJh/PV9igNqhK21p.	Customer	2026-11-01 10:00:00+08	customer3@example.com
15	customer4	$2a$11$8h/tSzZQfmk.i/UXSuzMV.bI1KskWeFj59PRrJh/PV9igNqhK21p.	Customer	2026-11-01 10:00:00+08	customer4@example.com
16	customer5	$2a$11$8h/tSzZQfmk.i/UXSuzMV.bI1KskWeFj59PRrJh/PV9igNqhK21p.	Customer	2026-11-01 10:00:00+08	customer5@example.com
17	customer6	$2a$11$8h/tSzZQfmk.i/UXSuzMV.bI1KskWeFj59PRrJh/PV9igNqhK21p.	Customer	2026-11-01 10:00:00+08	customer6@example.com
18	customer7	$2a$11$8h/tSzZQfmk.i/UXSuzMV.bI1KskWeFj59PRrJh/PV9igNqhK21p.	Customer	2026-11-01 10:00:00+08	customer7@example.com
19	customer8	$2a$11$8h/tSzZQfmk.i/UXSuzMV.bI1KskWeFj59PRrJh/PV9igNqhK21p.	Customer	2026-11-01 10:00:00+08	customer8@example.com
12	customer1	$2a$11$8h/tSzZQfmk.i/UXSuzMV.bI1KskWeFj59PRrJh/PV9igNqhK21p.	Customer	2026-11-01 10:00:00+08	customer1@example.com
3	vendor2	$2a$11$8h/tSzZQfmk.i/UXSuzMV.bI1KskWeFj59PRrJh/PV9igNqhK21p.	Vendor	2026-11-01 10:00:00+08	\N
4	vendor3	$2a$11$8h/tSzZQfmk.i/UXSuzMV.bI1KskWeFj59PRrJh/PV9igNqhK21p.	Vendor	2026-11-01 10:00:00+08	\N
5	vendor4	$2a$11$8h/tSzZQfmk.i/UXSuzMV.bI1KskWeFj59PRrJh/PV9igNqhK21p.	Vendor	2026-11-01 10:00:00+08	\N
6	vendor5	$2a$11$8h/tSzZQfmk.i/UXSuzMV.bI1KskWeFj59PRrJh/PV9igNqhK21p.	Vendor	2026-11-01 10:00:00+08	\N
7	vendor6	$2a$11$8h/tSzZQfmk.i/UXSuzMV.bI1KskWeFj59PRrJh/PV9igNqhK21p.	Vendor	2026-11-01 10:00:00+08	\N
8	vendor7	$2a$11$8h/tSzZQfmk.i/UXSuzMV.bI1KskWeFj59PRrJh/PV9igNqhK21p.	Vendor	2026-11-01 10:00:00+08	\N
9	vendor8	$2a$11$8h/tSzZQfmk.i/UXSuzMV.bI1KskWeFj59PRrJh/PV9igNqhK21p.	Vendor	2026-11-01 10:00:00+08	\N
10	vendor9	$2a$11$8h/tSzZQfmk.i/UXSuzMV.bI1KskWeFj59PRrJh/PV9igNqhK21p.	Vendor	2026-11-01 10:00:00+08	\N
11	vendor10	$2a$11$8h/tSzZQfmk.i/UXSuzMV.bI1KskWeFj59PRrJh/PV9igNqhK21p.	Vendor	2026-11-01 10:00:00+08	\N
\.


--
-- Data for Name: Tables; Type: TABLE DATA; Schema: public; Owner: -
--

COPY public."Tables" ("TableId", "TableNumber", "QRCodeImage", "IsActive") FROM stdin;
11	11	data:image/png;base64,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	t
1	Table 1	data:image/png;base64,iVBORw0KGgoAAAANSUhEUgAAA9QAAAPUAQAAAABkr0wpAAAF3ElEQVR4nO3dW27bMBCFYe+g+99ld5AWSAyScxEl2YhfPj0Uja1ogsHMOb9ISnx8fez4+xBbztWaHqMtNJWX8FDsgJmwIkZ2b/CJw/2YnKs1PUZbaCov4aHYATNhRYzs3uAzh/sxOVdreoy20FRewkOxA2bCij0jP+Lx5/uM72P8b/7i//9+/lm+2F1UbDlXa3qMttBUXsJDscMtZhqfP3/8QbUZ8B6hzMZn81XCj1UMseVcrekx2kJTeQkPxQ43mGkQXRhfG+QWoC+Nwy2n1BcVW87Vmh6jLTSVl/BQ7PAmZgqjcmk+dIy+VdortpyrNT1GW2gqL+Gh2OFXmGkenFsmWqsxu/BrYsu5WtNjtIWm8hIeih3ey0z1j88Fa9WP6dcWwnth/ZrYcq7W9Bhtoam8hIdih/3zoW/4J1+05DWx5Vyt6THaQlN5CQ/FDjtmqo6wYK2eDx1fhMdSlzGz4tfElnO1psdoC03lJTwUO1xjpvFgebWILb+xIw3GjbVz4Rn15QJiy7la02O0habyEh6KHW4y09f5laGp0ZYQ1R8gtpyrNT1GW2gqL+Gh2OFFZmqfJU0AvAzGhauHNfLz5RMEii3nak2P0Raaykt4KHa4wkzjjHFagLZqe6o0ZFAx3HKe2HKu1vQYbaGpvISHYodbzBRmTMPE+vxZ3j6kvjeoCLEbXxNbztWaHqMtNJWX8FDscIqZDraiyiB3gITVwNuOFcWWc7Wmx2gLTeUlPBQ7HDJT+5BoDV7NUT04msbhxJZztabHaAtN5SU8FDvcYKa0+cEyUJYYLjx4uhzpjW15olRsOVdreoy20FRewkOxw3VmGtOezWMFaXugMYs5GHm5YwogJ7acqzU9RltoKi/hodjhFWYKo2XtNqHNpu9pLjX8KfvxNbHlXK3pMdpCU3kJD8UOp8bX6qnURULSYFz17rcd9Ykt52pNj9EWmspLeCh2uMZM4YxmwVoYMmtPngfO8so4seVcrekx2kJTeQkPxQ5XmengFbgt0uUvqrDzEFz3fKjYcq7W9Bhtoam8hIdih4vMFL74QbAw3DYmRcd51XxofVGx5Vyt6THaQlN5CQ/FDteYqSW3dqSueaVuOMSWc7Wmx2gLTeUlPBQ7vI2Z2knMsMigitg+gzC+2OwfKracqzU9RltoKi/hodhh977csAI6TKBWy9mqlYLdgrV2r3mx5Vyt6THaQlN5CQ/FDpeZqd35PTx3nN4A8kS6eljuFCuKLedqTY/RFprKS3godiiZ6dENj41NEpajWslWv6JgYTix5Vyt6THaQlN5CQ/FDreYKdzIzANyYVOrMWQ2AC29KKTZF15sOVdreoy20FRewkOxw0vMVENbHn0LNBcuXAPfjhXFlnO1psdoC03lJTwUOxwyU0Vk1bhZenq0fVJ0uXL4TGw5V2t6jLbQVF7CQ7HDfWYqhuEikR18Fla8Lcve9qwotpyrNT1GW2gqL+Gh2OEMM+XNpmb9rJ48eBLewf6hJ1lRbDlXa3qMttBUXsJDscMBMyXwWtghLVNrzkvP4e/f5yG2nKs1PUZbaCov4aHYYcdM1RFG1TrwiqvWDkCuZkWx5Vyt6THaQlN5CQ/FDifnJOthtPFbedwsrBadL9VOhYot52pNj9EWmspLeCh2uMVM1cqxsEfBMlAb2CxRXwC+/V5YYsu5WtNjtIWm8hIeih12zJQor9o/NL9+N51cjcPtWFFsOVdreoy20FRewkOxww1mqm702hd9HO3yXrzKTWw5V2t6jLbQVF7CQ7HDq8zU7kI1U9oAuTDm1gzGiS3nak2P0Raaykt4KHa4z0w1SoQRtGV5SbtpcarEw/d5iC3nak2P0Raaykt4KHbYM1M48rRnQuFxXtjGYLnKmfVrYsu5WtNjtIWm8hIeih12zPTbh9hyrtb0GG2hqbyEh2IHzIQVMbJ7g88c7sfkXK3pMdpCU3kJD8UOmAkrYmT3Bp853I/JuVrTY7SFpvISHoodMBNWDIz8D06t2YA4IBLCAAAAAElFTkSuQmCC	t
2	Table 2	data:image/png;base64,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	t
3	Table 3	data:image/png;base64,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	t
4	Table 4	data:image/png;base64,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	t
5	Table 5	data:image/png;base64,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	t
6	Table 6	data:image/png;base64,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	t
7	Table 7	data:image/png;base64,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	t
8	Table 8	data:image/png;base64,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	t
9	Table 9	data:image/png;base64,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	t
10	Table 10	data:image/png;base64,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	t
\.


--
-- Data for Name: VendorOrders; Type: TABLE DATA; Schema: public; Owner: -
--

COPY public."VendorOrders" ("VendorOrderId", "OrderId", "VendorId", "VendorTotal", "Status") FROM stdin;
45	24	1	14.00	Completed
46	25	2	9.50	Completed
42	21	12	100.00	Completed
47	25	10	2.80	Completed
48	26	3	16.50	Completed
49	27	5	11.00	Completed
50	27	10	2.60	Completed
51	28	4	14.00	Completed
52	29	6	16.50	Completed
53	29	10	2.80	Completed
54	30	7	23.00	Completed
55	31	8	9.50	Completed
56	31	10	3.50	Completed
57	32	9	12.00	Completed
58	33	1	13.00	Completed
59	33	10	2.80	Completed
60	34	2	20.50	Completed
61	35	3	17.00	Completed
62	36	5	12.50	Completed
63	36	10	2.80	Completed
64	37	4	20.00	Completed
65	38	6	34.00	Completed
66	38	10	3.80	Completed
67	39	7	28.50	Completed
68	40	8	23.50	Completed
69	40	10	2.60	Completed
70	41	9	13.50	Completed
71	42	1	25.00	Completed
72	43	2	15.00	Completed
73	43	10	2.50	Completed
74	44	3	16.00	Completed
75	45	4	9.00	Completed
76	45	10	2.80	Completed
77	46	5	8.50	Completed
78	47	7	22.00	Completed
79	47	10	3.50	Completed
80	48	8	19.50	Completed
81	49	9	11.00	Completed
82	50	1	12.50	Completed
83	50	10	2.80	Completed
84	51	2	19.00	Completed
85	52	3	10.50	Completed
86	52	10	3.80	Completed
87	53	4	9.50	Completed
88	53	9	5.50	Completed
89	54	5	11.50	Completed
90	54	10	2.80	Completed
91	55	6	16.00	Completed
92	56	7	21.00	Completed
93	57	8	21.00	Completed
94	57	10	2.60	Completed
95	58	9	15.00	Completed
96	59	1	14.50	Completed
97	60	2	13.50	Completed
98	60	10	2.80	Completed
99	61	3	19.00	Completed
100	62	4	14.00	Completed
101	62	10	3.80	Completed
102	63	5	12.00	Completed
103	64	6	18.50	Completed
104	64	10	2.80	Completed
105	65	7	30.50	Completed
106	66	8	21.50	Completed
107	67	9	10.50	Completed
108	67	10	2.50	Completed
109	68	1	19.50	Completed
110	69	2	12.50	Completed
111	69	10	2.60	Completed
112	70	3	14.00	Completed
113	71	4	19.50	Completed
114	72	5	8.00	Completed
115	72	10	2.80	Completed
116	73	6	22.50	Completed
117	74	7	20.00	Completed
118	75	8	21.50	Completed
119	75	10	3.50	Completed
120	76	1	12.50	Completed
121	76	2	9.50	Completed
122	76	10	2.80	Completed
123	77	3	10.50	Completed
124	77	4	9.50	Completed
125	77	9	5.50	Completed
126	78	5	8.00	Completed
127	78	10	2.60	Completed
128	79	6	16.50	Completed
129	80	7	16.50	Completed
130	80	10	3.50	Completed
131	81	8	21.50	Completed
132	82	9	14.00	Completed
133	83	1	27.00	Completed
134	84	2	23.00	Completed
135	84	10	2.80	Completed
136	85	3	15.00	Completed
137	86	4	18.50	Completed
138	87	5	6.50	Completed
139	87	10	2.50	Completed
140	88	6	34.00	Completed
141	89	7	39.50	Completed
142	89	10	2.80	Completed
143	90	8	19.50	Completed
144	91	9	12.00	Completed
145	92	1	18.00	Completed
146	93	2	20.50	Completed
147	93	10	2.60	Completed
148	94	3	28.50	Completed
149	95	4	24.50	Completed
150	96	5	13.00	Completed
151	97	6	16.00	Completed
152	97	10	3.80	Completed
153	98	7	27.50	Completed
154	99	8	21.00	Completed
155	99	10	2.80	Completed
156	100	9	10.50	Completed
157	101	1	16.00	Completed
158	102	2	11.00	Completed
159	102	10	3.50	Completed
160	103	5	4.50	Completed
161	103	10	2.80	Completed
43	22	12	100.00	Completed
44	23	7	23.00	Pending
1	1	1	12.50	Completed
2	1	10	2.80	Completed
3	2	1	12.50	Completed
4	2	10	2.80	Completed
5	3	1	12.50	Completed
6	3	9	5.50	Completed
7	3	10	2.80	Completed
8	4	2	9.50	Completed
9	4	10	3.50	Completed
10	5	2	9.50	Completed
11	5	10	3.80	Completed
12	6	3	10.50	Completed
13	6	10	2.60	Completed
14	7	3	10.50	Completed
15	7	10	2.60	Completed
16	8	4	9.50	Completed
17	8	10	2.80	Completed
18	9	4	9.50	Completed
19	9	10	2.80	Completed
20	10	5	4.00	Completed
21	10	10	2.80	Completed
22	11	5	3.50	Completed
23	11	10	2.80	Completed
24	12	6	14.00	Completed
25	12	10	2.80	Completed
26	13	7	16.50	Ready
27	13	10	3.50	Ready
28	14	7	23.00	Ready
29	14	10	3.50	Ready
30	15	8	9.50	Ready
31	15	10	3.80	Ready
32	16	2	9.50	Preparing
33	16	10	3.80	Preparing
34	17	1	12.50	Preparing
35	17	10	2.80	Preparing
36	18	1	12.50	Preparing
37	18	9	5.50	Preparing
38	19	3	10.50	Pending
39	19	10	2.60	Pending
40	20	2	9.50	Pending
41	20	10	3.50	Pending
\.


--
-- Data for Name: Vendors; Type: TABLE DATA; Schema: public; Owner: -
--

COPY public."Vendors" ("VendorId", "UserId", "VendorName", "Description", "IsActive") FROM stdin;
1	2	Mak Cik Siti Nasi Lemak	Authentic Malay village dishes, fragrant spiced coconut rice and savory sambals.	t
2	3	Ah Kow Hainanese Chicken Rice	Famous tender poached and crispy roasted chicken rice with specialty chili ginger sauce.	t
3	4	Ah Guan Penang Char Kway Teow	Signature wok-hei flat rice noodles, duck egg char kway teow and crispy prawn fritters.	t
4	5	Kak Rose Laksa & Noodles	Rich aromatic Nyonya laksa, sour spicy Penang asam laksa and traditional noodle soups.	t
5	6	Restoran Al-Barakah Roti Canai	Crispy freshly stretched roti canai, murtabak and aromatic dhal fish curries.	t
6	7	Warisan Satay Kajang	Charcoal grilled skewered chicken, beef, and lamb with rich chunky peanut gravy.	t
7	8	Uncle Bob Western Grill	Sizzling chicken chop, crispy fish & chips, grilled lamb shoulder and loaded cheesy sides.	t
8	9	Sizzling Claypot House	Scorching hot plate yee mee, classic claypot chicken rice and double-boiled herbal soups.	t
9	10	Penang Road Famous Cendol & ABC	Traditional shaved ice desserts, authentic Gula Melaka cendol and colorful Ais Kacang.	t
10	11	Uncle Lim Kopitiam Beverages	Authentic Hainan coffee, frothy iced teh tarik, fresh calamansi lime juice and iced milo.	t
11	20	Pak Ali Nasi Lemak	\N	t
12	23	nasi lemak		t
\.


--
-- Data for Name: __EFMigrationsHistory; Type: TABLE DATA; Schema: public; Owner: -
--

COPY public."__EFMigrationsHistory" ("MigrationId", "ProductVersion") FROM stdin;
20260816154241_InitialCreate	8.0.2
20260816161320_ProtectTransactionHistory	8.0.2
20260831164337_AddPaymentMethod	8.0.2
20260901002443_AddMenuItemCategory	8.0.2
20260910031625_AddTableIsActive	8.0.2
20260914160700_AddItemCustomizations	8.0.2
20260916211958_AddCustomerToOrder	8.0.2
20261107013648_AddCustomerEmailAndPasswordResetTokens	8.0.2
\.


--
-- Name: AssociationRules_RuleId_seq; Type: SEQUENCE SET; Schema: public; Owner: -
--

SELECT pg_catalog.setval('public."AssociationRules_RuleId_seq"', 40, false);


--
-- Name: MenuItems_MenuItemId_seq; Type: SEQUENCE SET; Schema: public; Owner: -
--

SELECT pg_catalog.setval('public."MenuItems_MenuItemId_seq"', 54, true);


--
-- Name: ModifierOptions_Id_seq; Type: SEQUENCE SET; Schema: public; Owner: -
--

SELECT pg_catalog.setval('public."ModifierOptions_Id_seq"', 64, true);


--
-- Name: ModifierSections_Id_seq; Type: SEQUENCE SET; Schema: public; Owner: -
--

SELECT pg_catalog.setval('public."ModifierSections_Id_seq"', 22, true);


--
-- Name: OrderItems_OrderItemId_seq; Type: SEQUENCE SET; Schema: public; Owner: -
--

SELECT pg_catalog.setval('public."OrderItems_OrderItemId_seq"', 234, true);


--
-- Name: Orders_OrderId_seq; Type: SEQUENCE SET; Schema: public; Owner: -
--

SELECT pg_catalog.setval('public."Orders_OrderId_seq"', 103, true);


--
-- Name: PasswordResetTokens_TokenId_seq; Type: SEQUENCE SET; Schema: public; Owner: -
--

SELECT pg_catalog.setval('public."PasswordResetTokens_TokenId_seq"', 3, true);


--
-- Name: SystemUsers_UserId_seq; Type: SEQUENCE SET; Schema: public; Owner: -
--

SELECT pg_catalog.setval('public."SystemUsers_UserId_seq"', 24, true);


--
-- Name: Tables_TableId_seq; Type: SEQUENCE SET; Schema: public; Owner: -
--

SELECT pg_catalog.setval('public."Tables_TableId_seq"', 11, true);


--
-- Name: VendorOrders_VendorOrderId_seq; Type: SEQUENCE SET; Schema: public; Owner: -
--

SELECT pg_catalog.setval('public."VendorOrders_VendorOrderId_seq"', 161, true);


--
-- Name: Vendors_VendorId_seq; Type: SEQUENCE SET; Schema: public; Owner: -
--

SELECT pg_catalog.setval('public."Vendors_VendorId_seq"', 12, true);


--
-- Name: AssociationRules PK_AssociationRules; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public."AssociationRules"
    ADD CONSTRAINT "PK_AssociationRules" PRIMARY KEY ("RuleId");


--
-- Name: MenuItems PK_MenuItems; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public."MenuItems"
    ADD CONSTRAINT "PK_MenuItems" PRIMARY KEY ("MenuItemId");


--
-- Name: ModifierOptions PK_ModifierOptions; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public."ModifierOptions"
    ADD CONSTRAINT "PK_ModifierOptions" PRIMARY KEY ("Id");


--
-- Name: ModifierSections PK_ModifierSections; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public."ModifierSections"
    ADD CONSTRAINT "PK_ModifierSections" PRIMARY KEY ("Id");


--
-- Name: OrderItems PK_OrderItems; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public."OrderItems"
    ADD CONSTRAINT "PK_OrderItems" PRIMARY KEY ("OrderItemId");


--
-- Name: Orders PK_Orders; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public."Orders"
    ADD CONSTRAINT "PK_Orders" PRIMARY KEY ("OrderId");


--
-- Name: PasswordResetTokens PK_PasswordResetTokens; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public."PasswordResetTokens"
    ADD CONSTRAINT "PK_PasswordResetTokens" PRIMARY KEY ("TokenId");


--
-- Name: SystemUsers PK_SystemUsers; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public."SystemUsers"
    ADD CONSTRAINT "PK_SystemUsers" PRIMARY KEY ("UserId");


--
-- Name: Tables PK_Tables; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public."Tables"
    ADD CONSTRAINT "PK_Tables" PRIMARY KEY ("TableId");


--
-- Name: VendorOrders PK_VendorOrders; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public."VendorOrders"
    ADD CONSTRAINT "PK_VendorOrders" PRIMARY KEY ("VendorOrderId");


--
-- Name: Vendors PK_Vendors; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public."Vendors"
    ADD CONSTRAINT "PK_Vendors" PRIMARY KEY ("VendorId");


--
-- Name: __EFMigrationsHistory PK___EFMigrationsHistory; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public."__EFMigrationsHistory"
    ADD CONSTRAINT "PK___EFMigrationsHistory" PRIMARY KEY ("MigrationId");


--
-- Name: IX_AssociationRules_AntecedentItemId_ConsequentItemId; Type: INDEX; Schema: public; Owner: -
--

CREATE UNIQUE INDEX "IX_AssociationRules_AntecedentItemId_ConsequentItemId" ON public."AssociationRules" USING btree ("AntecedentItemId", "ConsequentItemId");


--
-- Name: IX_AssociationRules_ConsequentItemId; Type: INDEX; Schema: public; Owner: -
--

CREATE INDEX "IX_AssociationRules_ConsequentItemId" ON public."AssociationRules" USING btree ("ConsequentItemId");


--
-- Name: IX_MenuItems_VendorId; Type: INDEX; Schema: public; Owner: -
--

CREATE INDEX "IX_MenuItems_VendorId" ON public."MenuItems" USING btree ("VendorId");


--
-- Name: IX_ModifierOptions_ModifierSectionId; Type: INDEX; Schema: public; Owner: -
--

CREATE INDEX "IX_ModifierOptions_ModifierSectionId" ON public."ModifierOptions" USING btree ("ModifierSectionId");


--
-- Name: IX_ModifierSections_MenuItemId; Type: INDEX; Schema: public; Owner: -
--

CREATE INDEX "IX_ModifierSections_MenuItemId" ON public."ModifierSections" USING btree ("MenuItemId");


--
-- Name: IX_OrderItems_MenuItemId; Type: INDEX; Schema: public; Owner: -
--

CREATE INDEX "IX_OrderItems_MenuItemId" ON public."OrderItems" USING btree ("MenuItemId");


--
-- Name: IX_OrderItems_VendorOrderId; Type: INDEX; Schema: public; Owner: -
--

CREATE INDEX "IX_OrderItems_VendorOrderId" ON public."OrderItems" USING btree ("VendorOrderId");


--
-- Name: IX_Orders_CustomerId; Type: INDEX; Schema: public; Owner: -
--

CREATE INDEX "IX_Orders_CustomerId" ON public."Orders" USING btree ("CustomerId");


--
-- Name: IX_Orders_TableId; Type: INDEX; Schema: public; Owner: -
--

CREATE INDEX "IX_Orders_TableId" ON public."Orders" USING btree ("TableId");


--
-- Name: IX_PasswordResetTokens_TokenHash; Type: INDEX; Schema: public; Owner: -
--

CREATE INDEX "IX_PasswordResetTokens_TokenHash" ON public."PasswordResetTokens" USING btree ("TokenHash");


--
-- Name: IX_PasswordResetTokens_UserId; Type: INDEX; Schema: public; Owner: -
--

CREATE INDEX "IX_PasswordResetTokens_UserId" ON public."PasswordResetTokens" USING btree ("UserId");


--
-- Name: IX_SystemUsers_Email; Type: INDEX; Schema: public; Owner: -
--

CREATE UNIQUE INDEX "IX_SystemUsers_Email" ON public."SystemUsers" USING btree ("Email");


--
-- Name: IX_SystemUsers_Username; Type: INDEX; Schema: public; Owner: -
--

CREATE UNIQUE INDEX "IX_SystemUsers_Username" ON public."SystemUsers" USING btree ("Username");


--
-- Name: IX_Tables_TableNumber; Type: INDEX; Schema: public; Owner: -
--

CREATE UNIQUE INDEX "IX_Tables_TableNumber" ON public."Tables" USING btree ("TableNumber");


--
-- Name: IX_VendorOrders_OrderId_VendorId; Type: INDEX; Schema: public; Owner: -
--

CREATE UNIQUE INDEX "IX_VendorOrders_OrderId_VendorId" ON public."VendorOrders" USING btree ("OrderId", "VendorId");


--
-- Name: IX_VendorOrders_VendorId; Type: INDEX; Schema: public; Owner: -
--

CREATE INDEX "IX_VendorOrders_VendorId" ON public."VendorOrders" USING btree ("VendorId");


--
-- Name: IX_Vendors_UserId; Type: INDEX; Schema: public; Owner: -
--

CREATE UNIQUE INDEX "IX_Vendors_UserId" ON public."Vendors" USING btree ("UserId");


--
-- Name: AssociationRules FK_AssociationRules_MenuItems_AntecedentItemId; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public."AssociationRules"
    ADD CONSTRAINT "FK_AssociationRules_MenuItems_AntecedentItemId" FOREIGN KEY ("AntecedentItemId") REFERENCES public."MenuItems"("MenuItemId") ON DELETE RESTRICT;


--
-- Name: AssociationRules FK_AssociationRules_MenuItems_ConsequentItemId; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public."AssociationRules"
    ADD CONSTRAINT "FK_AssociationRules_MenuItems_ConsequentItemId" FOREIGN KEY ("ConsequentItemId") REFERENCES public."MenuItems"("MenuItemId") ON DELETE RESTRICT;


--
-- Name: MenuItems FK_MenuItems_Vendors_VendorId; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public."MenuItems"
    ADD CONSTRAINT "FK_MenuItems_Vendors_VendorId" FOREIGN KEY ("VendorId") REFERENCES public."Vendors"("VendorId") ON DELETE RESTRICT;


--
-- Name: ModifierOptions FK_ModifierOptions_ModifierSections_ModifierSectionId; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public."ModifierOptions"
    ADD CONSTRAINT "FK_ModifierOptions_ModifierSections_ModifierSectionId" FOREIGN KEY ("ModifierSectionId") REFERENCES public."ModifierSections"("Id") ON DELETE CASCADE;


--
-- Name: ModifierSections FK_ModifierSections_MenuItems_MenuItemId; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public."ModifierSections"
    ADD CONSTRAINT "FK_ModifierSections_MenuItems_MenuItemId" FOREIGN KEY ("MenuItemId") REFERENCES public."MenuItems"("MenuItemId") ON DELETE CASCADE;


--
-- Name: OrderItems FK_OrderItems_MenuItems_MenuItemId; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public."OrderItems"
    ADD CONSTRAINT "FK_OrderItems_MenuItems_MenuItemId" FOREIGN KEY ("MenuItemId") REFERENCES public."MenuItems"("MenuItemId") ON DELETE RESTRICT;


--
-- Name: OrderItems FK_OrderItems_VendorOrders_VendorOrderId; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public."OrderItems"
    ADD CONSTRAINT "FK_OrderItems_VendorOrders_VendorOrderId" FOREIGN KEY ("VendorOrderId") REFERENCES public."VendorOrders"("VendorOrderId") ON DELETE RESTRICT;


--
-- Name: Orders FK_Orders_SystemUsers_CustomerId; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public."Orders"
    ADD CONSTRAINT "FK_Orders_SystemUsers_CustomerId" FOREIGN KEY ("CustomerId") REFERENCES public."SystemUsers"("UserId") ON DELETE SET NULL;


--
-- Name: Orders FK_Orders_Tables_TableId; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public."Orders"
    ADD CONSTRAINT "FK_Orders_Tables_TableId" FOREIGN KEY ("TableId") REFERENCES public."Tables"("TableId") ON DELETE RESTRICT;


--
-- Name: PasswordResetTokens FK_PasswordResetTokens_SystemUsers_UserId; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public."PasswordResetTokens"
    ADD CONSTRAINT "FK_PasswordResetTokens_SystemUsers_UserId" FOREIGN KEY ("UserId") REFERENCES public."SystemUsers"("UserId") ON DELETE CASCADE;


--
-- Name: VendorOrders FK_VendorOrders_Orders_OrderId; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public."VendorOrders"
    ADD CONSTRAINT "FK_VendorOrders_Orders_OrderId" FOREIGN KEY ("OrderId") REFERENCES public."Orders"("OrderId") ON DELETE RESTRICT;


--
-- Name: VendorOrders FK_VendorOrders_Vendors_VendorId; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public."VendorOrders"
    ADD CONSTRAINT "FK_VendorOrders_Vendors_VendorId" FOREIGN KEY ("VendorId") REFERENCES public."Vendors"("VendorId") ON DELETE RESTRICT;


--
-- Name: Vendors FK_Vendors_SystemUsers_UserId; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public."Vendors"
    ADD CONSTRAINT "FK_Vendors_SystemUsers_UserId" FOREIGN KEY ("UserId") REFERENCES public."SystemUsers"("UserId") ON DELETE RESTRICT;


--
-- PostgreSQL database dump complete
--

\unrestrict qijUZSjZBaSjXQjCl8kHW8GlVVgJi01cjMR7BPAAasaMc0ezffVBxKAqdYnEO72

