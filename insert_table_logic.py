import os

with open('src/FoodCourt.WebAPI/wwwroot/js/admin-ui.js', 'r', encoding='utf-8') as f:
    admin_js = f.read()

# Extract from window.makeTableSortable up to the end of the search module (before AdminApi)
start_marker = '// --- Generic Table Sorting Module ---'
end_marker = 'const AdminApi = {'

start_idx = admin_js.find(start_marker)
end_idx = admin_js.find(end_marker)

if start_idx != -1 and end_idx != -1:
    table_logic = admin_js[start_idx:end_idx]
    
    with open('src/FoodCourt.WebAPI/wwwroot/js/vendor-ui.js', 'r', encoding='utf-8') as f:
        vendor_js = f.read()
    
    # Prepend it after the first comment
    lines = vendor_js.split('\n')
    header = lines[0] + '\n' + lines[1] + '\n\n'
    rest = '\n'.join(lines[2:])
    
    new_vendor_js = header + table_logic + rest
    
    with open('src/FoodCourt.WebAPI/wwwroot/js/vendor-ui.js', 'w', encoding='utf-8') as f:
        f.write(new_vendor_js)
    
    print('Successfully inserted table logic into vendor-ui.js')
else:
    print('Failed to find markers')
