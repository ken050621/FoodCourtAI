// vendor-ui.js


// --- Generic Table Sorting Module ---
window.makeTableSortable = function(table) {
    if (!table) return;
    const headers = table.querySelectorAll('thead th');
    headers.forEach((th, index) => {
        if (th.classList.contains('sort-bound')) return;
        
        const txt = th.innerText.trim().toLowerCase();
        if (th.classList.contains('no-sort') || txt === 'actions' || txt === '' || txt === 'qr code') {
            th.classList.add('sort-bound'); 
            return;
        }
        
        th.classList.add('sort-bound');
        th.style.cursor = 'pointer';
        th.title = 'Click to sort';
        
        const textSpan = document.createElement('span');
        textSpan.innerHTML = th.innerHTML;
        th.innerHTML = '';
        th.appendChild(textSpan);
        
        const indicator = document.createElement('span');
        indicator.className = 'ms-1 sort-indicator text-muted';
        th.appendChild(indicator);
        
        th.addEventListener('click', () => {
            const tbody = table.querySelector('tbody');
            if(!tbody) return;
            
            headers.forEach(h => {
                if(h !== th) {
                    h.dataset.sortDir = '';
                    const ind = h.querySelector('.sort-indicator');
                    if(ind) ind.textContent = '';
                }
            });
            
            const isAsc = th.dataset.sortDir !== 'asc';
            th.dataset.sortDir = isAsc ? 'asc' : 'desc';
            indicator.textContent = isAsc ? '↑' : '↓';
            
            const rows = Array.from(tbody.querySelectorAll('tr:not(.search-no-result)'));
            if(rows.length <= 1) {
                const inner = rows[0] ? rows[0].innerText : '';
                if(inner.includes('No ') || inner.includes('Loading') || inner.includes('Generate') || inner.includes('Error')) return;
            }
            
            rows.sort((a, b) => {
                const cellA = a.querySelectorAll('td, th')[index];
                const cellB = b.querySelectorAll('td, th')[index];
                if (!cellA || !cellB) return 0;
                
                let valA = cellA.innerText.trim();
                let valB = cellB.innerText.trim();
                
                if(valA.startsWith('RM')) valA = valA.replace('RM', '').trim();
                if(valB.startsWith('RM')) valB = valB.replace('RM', '').trim();
                if(valA.startsWith('#')) valA = valA.replace('#', '').trim();
                if(valB.startsWith('#')) valB = valB.replace('#', '').trim();
                
                let cmp = 0;
                const nA = Number(valA);
                const nB = Number(valB);
                
                if (!isNaN(nA) && !isNaN(nB) && valA !== '' && valB !== '') {
                    cmp = nA - nB;
                } else {
                    const dA = Date.parse(valA);
                    const dB = Date.parse(valB);
                    if (!isNaN(dA) && !isNaN(dB) && isNaN(valA) && valA.length > 5) {
                        cmp = dA - dB;
                    } else {
                        cmp = valA.localeCompare(valB);
                    }
                }
                return isAsc ? cmp : -cmp;
            });
            
            rows.forEach(r => tbody.appendChild(r));
        });
    });
};

const tableObserver = new MutationObserver(() => {
    document.querySelectorAll('.table').forEach(table => {
        if(window.makeTableSortable) window.makeTableSortable(table);
    });
});
tableObserver.observe(document.body, { childList: true, subtree: true });

document.addEventListener("DOMContentLoaded", () => {
    document.querySelectorAll('.table').forEach(table => window.makeTableSortable(table));
});
// ------------------------------------

// --- Generic Table Search Module ---
window.bindTableSearch = function(input) {
    if (input.classList.contains('search-bound')) return;
    input.classList.add('search-bound');
    
    input.addEventListener('input', (e) => {
        const table = document.querySelector(input.getAttribute('data-table-target'));
        if (!table) return;
        
        const term = e.target.value.toLowerCase().trim();
        const tbody = table.querySelector('tbody');
        if (!tbody) return;
        
        let noResultRow = tbody.querySelector('.search-no-result');
        if (noResultRow) noResultRow.remove();
        
        const rows = Array.from(tbody.querySelectorAll('tr'));
        let visibleCount = 0;
        let dataRowCount = 0;
        
        rows.forEach(row => {
            const text = row.innerText.toLowerCase();
            // Skip placeholders
            if (row.classList.contains('search-no-result') || text.includes('loading') || (text.includes('no ') && row.children.length === 1)) {
                return;
            }
            dataRowCount++;
            if (term === '' || text.includes(term)) {
                row.style.display = '';
                visibleCount++;
            } else {
                row.style.display = 'none';
            }
        });
        
        if (visibleCount === 0 && dataRowCount > 0 && term !== '') {
            const cols = table.querySelectorAll('thead th').length || 1;
            tbody.insertAdjacentHTML('beforeend', `<tr class="search-no-result"><td colspan="${cols}" class="text-center text-danger py-4">No matching results found for "${e.target.value}"</td></tr>`);
        }
    });
};

const searchObserver = new MutationObserver(() => {
    document.querySelectorAll('.table-search-input').forEach(input => {
        if(window.bindTableSearch) window.bindTableSearch(input);
    });
});
searchObserver.observe(document.body, { childList: true, subtree: true });

document.addEventListener("DOMContentLoaded", () => {
    document.querySelectorAll('.table-search-input').forEach(input => window.bindTableSearch(input));
});
// ------------------------------------

// --- Generic Table Search Module ---
window.bindTableSearch = function(input) {
    if (input.classList.contains('search-bound')) return;
    input.classList.add('search-bound');
    
    input.addEventListener('input', (e) => {
        const table = document.querySelector(input.getAttribute('data-table-target'));
        if (!table) return;
        
        const term = e.target.value.toLowerCase().trim();
        const tbody = table.querySelector('tbody');
        if (!tbody) return;
        
        let noResultRow = tbody.querySelector('.search-no-result');
        if (noResultRow) noResultRow.remove();
        
        const rows = Array.from(tbody.querySelectorAll('tr'));
        let visibleCount = 0;
        let dataRowCount = 0;
        
        rows.forEach(row => {
            const text = row.innerText.toLowerCase();
            if (row.classList.contains('search-no-result') || text.includes('loading') || (text.includes('no ') && row.children.length === 1)) {
                return;
            }
            dataRowCount++;
            if (term === '' || text.includes(term)) {
                row.style.display = '';
                visibleCount++;
            } else {
                row.style.display = 'none';
            }
        });
        
        if (visibleCount === 0 && dataRowCount > 0 && term !== '') {
            const cols = table.querySelectorAll('thead th').length || 1;
            tbody.insertAdjacentHTML('beforeend', `<tr class="search-no-result"><td colspan="${cols}" class="text-center text-danger py-4">No matching results found for "${e.target.value}"</td></tr>`);
        }
    });
};

const searchObserver = new MutationObserver(() => {
    document.querySelectorAll('.table-search-input').forEach(input => {
        if(window.bindTableSearch) window.bindTableSearch(input);
    });
});
searchObserver.observe(document.body, { childList: true, subtree: true });

document.addEventListener("DOMContentLoaded", async function() {
    
    // Auth Check — await so the page stays hidden (visibility:hidden in CSS) until auth resolves
    if (!window.location.pathname.includes("login.html")) {
        const me = await VendorApi.requireAuth();
        
        // Vendor Name Population — use /api/auth/me data returned by requireAuth
        // (avoids calling getDashboardStats on every page just to get the vendor name)
        if (me && me.vendorName) {
            document.querySelectorAll(".vendor-name-display").forEach(el => el.textContent = me.vendorName);
        }
    }

    // Logout Handling
    const logoutBtns = document.querySelectorAll(".btnLogout");
    logoutBtns.forEach(btn => {
        btn.addEventListener("click", async () => {
            await VendorApi.logout();
            window.location.href = "/vendor/login.html";
        });
    });

    // ---------------------------------------------------------
    // PAGE: LOGIN
    // ---------------------------------------------------------
    const loginForm = document.getElementById("vendorLoginForm");
    if (loginForm) {
        loginForm.addEventListener("submit", async (e) => {
            e.preventDefault();
            const btn = document.getElementById("btnLoginSubmit");
            const errorDiv = document.getElementById("loginError");
            
            btn.disabled = true;
            btn.textContent = 'Authenticating...';
            errorDiv.classList.add("d-none");

            try {
                const username = document.getElementById("username").value;
                const password = document.getElementById("password").value;
                const data = await VendorApi.login(username, password);
                if (data.role === 'Vendor') {
                    window.location.href = "/vendor/dashboard.html";
                } else {
                    window.location.href = "/access-denied.html";
                }
            } catch (err) {
                errorDiv.textContent = err.message;
                errorDiv.classList.remove("d-none");
                btn.disabled = false;
                btn.textContent = 'Login';
            }
        });
    }

    // ---------------------------------------------------------
    // PAGE: DASHBOARD
    // ---------------------------------------------------------
    if (document.getElementById("dashboardStats")) {
        const recentOrdersBody = document.getElementById("recentOrdersBody");

        try {
            const stats = await VendorApi.getDashboardStats();
            document.getElementById("statTotalOrders").textContent = stats.totalOrders;
            document.getElementById("statPending").textContent = stats.pendingCount;
            document.getElementById("statPreparing").textContent = stats.preparingCount;
            document.getElementById("statReady").textContent = stats.readyCount;
            document.getElementById("statRevenue").textContent = "RM " + stats.todayRevenue.toFixed(2);
        } catch (e) {
            // Stats failed — show dashes but don't block the orders table
            ["statTotalOrders","statPending","statPreparing","statReady"].forEach(id => {
                const el = document.getElementById(id);
                if (el) el.textContent = "--";
            });
            const rev = document.getElementById("statRevenue");
            if (rev) rev.textContent = "RM --";
        }

        // Load recent orders table
        if (recentOrdersBody) {
            try {
                const orders = await VendorApi.getOrders();
                if (orders.length === 0) {
                    recentOrdersBody.innerHTML = '<tr><td colspan="5" class="text-center text-muted">No recent orders.</td></tr>';
                } else {
                    recentOrdersBody.innerHTML = '';
                    orders.slice(0, 5).forEach(order => {
                        let badgeClass = 'bg-secondary';
                        if (order.status === 'Pending') badgeClass = 'bg-warning text-dark';
                        else if (order.status === 'Preparing') badgeClass = 'bg-info text-dark';
                        else if (order.status === 'Ready') badgeClass = 'bg-success';

                        const tr = document.createElement('tr');
                        tr.innerHTML = `
                            <td class="fw-bold">#${order.id}</td>
                            <td>${order.time}</td>
                            <td>${order.ref}</td>
                            <td>RM ${(order.total ?? 0).toFixed(2)}</td>
                            <td><span class="badge ${badgeClass}">${order.status}</span></td>
                        `;
                        recentOrdersBody.appendChild(tr);
                    });
                }
            } catch (e) {
                recentOrdersBody.innerHTML = '<tr><td colspan="5" class="text-center text-danger">Failed to load orders. Please refresh.</td></tr>';
            }
        }
    }

    // ---------------------------------------------------------
    // PAGE: MENU
    // ---------------------------------------------------------
    const menuTableBody = document.getElementById("menuTableBody");
    if (menuTableBody) {
        let allItems = [];
        
        const renderMenu = (items) => {
            menuTableBody.innerHTML = '';
            if(items.length === 0) {
                menuTableBody.innerHTML = '<tr><td colspan="7" class="text-center text-muted">No menu items found.</td></tr>';
                return;
            }

            items.forEach(item => {
                const tr = document.createElement('tr');
                tr.innerHTML = `
                    <td>
                        <img src="${item.img}" alt="${item.name}" style="width: 40px; height: 40px; object-fit: cover; border-radius: 4px;" onerror="this.src='https://images.unsplash.com/photo-1626804475297-41609ea004eb?w=300&q=80'">
                    </td>
                    <td class="fw-bold">${item.name} <br><small class="text-muted fw-normal">${item.description || ''}</small></td>
                    <td><span class="badge bg-light text-dark border">${item.category || 'Uncategorized'}</span></td>
                    <td>RM ${item.price.toFixed(2)}</td>
                    <td>${item.stock}</td>
                    <td>
                        <div class="form-check form-switch m-0">
                            <input class="form-check-input toggle-availability" type="checkbox" data-id="${item.id}" ${item.isAvailable ? 'checked' : ''}>
                        </div>
                    </td>
                    <td>
                        <button class="btn btn-sm btn-outline-secondary py-0 px-2 edit-item-btn" data-id="${item.id}" title="Edit"><i class="bi bi-pencil"></i></button>
                        <button class="btn btn-sm btn-outline-danger py-0 px-2 delete-item-btn" data-id="${item.id}" title="Delete"><i class="bi bi-trash"></i></button>
                    </td>
                `;
                menuTableBody.appendChild(tr);
            });

            document.querySelectorAll('.toggle-availability').forEach(toggle => {
                toggle.addEventListener('change', async (e) => {
                    const id = parseInt(e.target.getAttribute('data-id'));
                    await VendorApi.toggleMenuItemAvailability(id);
                });
            });

            document.querySelectorAll('.edit-item-btn').forEach(btn => {
                btn.addEventListener('click', (e) => {
                    const id = parseInt(e.currentTarget.getAttribute('data-id'));
                    const item = allItems.find(i => i.id === id);
                    if (item) {
                        document.getElementById('itemId').value = item.id;
                        document.getElementById('itemName').value = item.name;
                        document.getElementById('itemCategory').value = item.category || '';
                        document.getElementById('itemDesc').value = item.description || '';
                        document.getElementById('itemPrice').value = item.price;
                        document.getElementById('itemStock').value = item.stock;
                        document.getElementById('itemImage').value = ""; // Can't set file input
                        
                        document.querySelector('#addItemModal .modal-title').textContent = 'Edit Menu Item';
                        const modal = new bootstrap.Modal(document.getElementById('addItemModal'));
                        modal.show();
                    }
                });
            });

            document.querySelectorAll('.delete-item-btn').forEach(btn => {
                btn.addEventListener('click', async (e) => {
                    if(confirm('Are you sure you want to delete this item?')) {
                        const id = parseInt(e.currentTarget.getAttribute('data-id'));
                        await VendorApi.deleteMenuItem(id);
                        await loadMenu();
                    }
                });
            });
        };

        const loadMenu = async () => {
            allItems = await VendorApi.getMenuItems();
            filterMenu(); // apply current filters
        };

        const searchInput = document.querySelector('input[placeholder="Search menu..."]');
        const categorySelect = document.querySelector('select.form-select');
        
        const filterMenu = () => {
            const term = searchInput ? searchInput.value.toLowerCase() : '';
            const cat = categorySelect ? categorySelect.value : 'All Categories';
            
            const filtered = allItems.filter(item => {
                const matchName = item.name.toLowerCase().includes(term) || (item.description && item.description.toLowerCase().includes(term));
                const matchCat = cat === 'All Categories' || item.category === cat;
                return matchName && matchCat;
            });
            renderMenu(filtered);
        };

        if (searchInput) searchInput.addEventListener('input', filterMenu);
        if (categorySelect) categorySelect.addEventListener('change', filterMenu);

        await loadMenu();
        // Reveal the page now that data is loaded — html was hidden to prevent empty-table flash
        document.documentElement.style.visibility = 'visible';


        // Setup modal reset on open for Add
        const addBtn = document.querySelector('[data-bs-target="#addItemModal"]');
        if (addBtn) {
            addBtn.addEventListener('click', () => {
                document.getElementById('addItemForm').reset();
                document.getElementById('itemId').value = '';
                document.querySelector('#addItemModal .modal-title').textContent = 'Add New Menu Item';
            });
        }

        const addItemForm = document.getElementById("addItemForm");
        if(addItemForm) {
            addItemForm.addEventListener("submit", async (e) => {
                e.preventDefault();
                
                const formData = new FormData();
                formData.append('Name', document.getElementById("itemName").value);
                formData.append('Category', document.getElementById("itemCategory").value);
                formData.append('Description', document.getElementById("itemDesc").value);
                formData.append('Price', document.getElementById("itemPrice").value);
                formData.append('Stock', document.getElementById("itemStock").value);
                formData.append('IsAvailable', 'true');
                
                const fileInput = document.getElementById("itemImage");
                if (fileInput.files.length > 0) {
                    formData.append('Image', fileInput.files[0]);
                }

                const itemId = document.getElementById('itemId').value;
                
                let btn = addItemForm.querySelector('button[type="submit"]');
                let origText = btn.textContent;
                btn.disabled = true;
                btn.textContent = 'Saving...';

                try {
                    if (itemId) {
                        await VendorApi.updateMenuItem(itemId, formData);
                    } else {
                        await VendorApi.addMenuItem(formData);
                    }
                    
                    const modal = bootstrap.Modal.getInstance(document.getElementById('addItemModal'));
                    modal.hide();
                    addItemForm.reset();
                    await loadMenu();
                } finally {
                    btn.disabled = false;
                    btn.textContent = origText;
                }
            });
        }
    }

    // ---------------------------------------------------------
    // PAGE: ORDERS
    // ---------------------------------------------------------
    if (document.getElementById("ordersBoard")) {
        const loadOrders = async () => {
            const orders = await VendorApi.getOrders();
            
            const pendingCol = document.getElementById("colPending");
            const preparingCol = document.getElementById("colPreparing");
            const readyCol = document.getElementById("colReady");
            
            pendingCol.innerHTML = ''; preparingCol.innerHTML = ''; readyCol.innerHTML = '';

            const createOrderCard = (order) => {
                const card = document.createElement('div');
                card.className = `order-ticket`;
                
                let actionBtn = '';
                if(order.status === 'Pending') {
                    actionBtn = `<button class="btn btn-pos btn-pos-primary w-100 mt-2 transition-status-btn" data-id="${order.id}" data-next="Preparing">Accept & Prepare</button>`;
                } else if(order.status === 'Preparing') {
                    actionBtn = `<button class="btn btn-pos btn-success w-100 mt-2 transition-status-btn" data-id="${order.id}" data-next="Ready">Mark Ready</button>`;
                }

                let itemsHtml = order.items.map(i => `<div class="order-ticket-item"><span>${i.qty}x ${i.name}</span><span>RM ${(i.qty * i.price).toFixed(2)}</span></div>`).join('');

                card.innerHTML = `
                    <div class="order-ticket-header">
                        <span class="order-ticket-id">#${order.id}</span>
                        <span class="order-ticket-time">${order.time}</span>
                    </div>
                    <div class="mb-2"><span class="badge bg-light text-dark border"><i class="bi bi-person"></i> ${order.ref}</span></div>
                    <div class="order-ticket-items">${itemsHtml}</div>
                    <div class="order-ticket-total">
                        <span>Total</span>
                        <span>RM ${order.total.toFixed(2)}</span>
                    </div>
                    ${actionBtn}
                `;
                return card;
            };

            orders.forEach(order => {
                if (order.status === 'Pending') pendingCol.appendChild(createOrderCard(order));
                else if (order.status === 'Preparing') preparingCol.appendChild(createOrderCard(order));
                else if (order.status === 'Ready') readyCol.appendChild(createOrderCard(order));
            });

            document.querySelectorAll('.transition-status-btn').forEach(btn => {
                btn.addEventListener('click', async (e) => {
                    const id = e.target.getAttribute('data-id');
                    const nextStatus = e.target.getAttribute('data-next');
                    e.target.disabled = true;
                    e.target.textContent = 'Updating...';
                    await VendorApi.updateOrderStatus(id, nextStatus);
                    loadOrders();
                });
            });
        };

        await loadOrders();
        // Reveal the page after first load
        document.documentElement.style.visibility = 'visible';

        // Poll every 10 seconds so new customer orders appear without manual refresh
        setInterval(loadOrders, 10000);
    }
});
