document.addEventListener("DOMContentLoaded", async () => {
    
    // 1. Login Form Handling
    const loginForm = document.getElementById("vendorLoginForm");
    if (loginForm) {
        loginForm.addEventListener("submit", async (e) => {
            e.preventDefault();
            const btn = document.getElementById("btnLoginSubmit");
            const errBox = document.getElementById("loginError");
            btn.disabled = true;
            btn.textContent = "Authenticating...";
            errBox.classList.add("d-none");

            try {
                await window.VendorApi.login(
                    document.getElementById("username").value,
                    document.getElementById("password").value
                );
                window.location.href = "/vendor/dashboard.html";
            } catch (err) {
                errBox.textContent = err.message;
                errBox.classList.remove("d-none");
                btn.disabled = false;
                btn.textContent = "Login";
            }
        });
        // Reveal the login page
        document.documentElement.style.visibility = 'visible';
        return; // Do NOT run checkAuth or dashboard logic on login page
    }

    // 2. Authentication for protected pages
    const user = await window.VendorApi.checkAuth();
    if (!user) return; // checkAuth handles redirect

    // Display vendor name (stored in localStorage or from API)
    const adminNameDisplay = document.querySelector(".vendor-name-display");
    if (adminNameDisplay && user.username) {
        // Will be overwritten by dashboard stats if available, but good fallback
        adminNameDisplay.textContent = user.username;
    }

    // 3. Logout Handling
    document.querySelectorAll(".btnLogout").forEach(btn => {
        btn.addEventListener('click', () => window.VendorApi.logout());
    });

    // ---------------------------------------------------------
    // PAGE: DASHBOARD
    // ---------------------------------------------------------
    const dashboardStats = document.getElementById("dashboardStats");
    if (dashboardStats) {
        const loadDashboardStats = async (isBackground = false) => {
            try {
                const stats = await window.VendorApi.getDashboardStats();
                
                const nameEls = document.querySelectorAll(".vendor-name-display");
                nameEls.forEach(el => el.textContent = stats.vendorName);

                document.getElementById("statTotalOrders").textContent = stats.totalOrders;
                document.getElementById("statRevenue").textContent = "RM " + stats.todayRevenue.toFixed(2);
                
                document.getElementById("statPending").textContent = stats.pendingCount;
                document.getElementById("statPreparing").textContent = stats.preparingCount;
                document.getElementById("statReady").textContent = stats.readyCount;

                // Recent Orders list
                const tbody = document.getElementById("recentOrdersTbody");
                if (tbody && stats.recentOrders) {
                    if (stats.recentOrders.length === 0) {
                        const emptyHtml = '<tr><td colspan="5" class="text-center py-4 text-muted">No recent orders</td></tr>';
                        if (tbody.innerHTML !== emptyHtml) tbody.innerHTML = emptyHtml;
                    } else {
                        let html = '';
                        stats.recentOrders.forEach(o => {
                            let badge = 'bg-secondary';
                            if (o.status === 'Preparing') badge = 'bg-info text-dark';
                            if (o.status === 'Ready') badge = 'bg-success';
                            if (o.status === 'Completed') badge = 'bg-dark';

                            html += 
                                <tr>
                                    <td class="fw-bold">#</td>
                                    <td><span class="badge "></span></td>
                                    <td class="text-accent fw-bold">RM </td>
                                    <td class="text-muted small"></td>
                                </tr>
                            ;
                        });
                        if (tbody.innerHTML !== html) tbody.innerHTML = html;
                    }
                }
            } catch (e) {
                if (!isBackground) console.error("Failed to load dashboard stats", e);
            } finally {
                document.documentElement.style.visibility = 'visible';
            }
        };

        await loadDashboardStats(false);
        setInterval(() => loadDashboardStats(true), 8000);
    }

    // ---------------------------------------------------------
    // PAGE: MENU
    // ---------------------------------------------------------
    if (document.getElementById("menuContainer")) {
        const tbody = document.getElementById("menuTbody");
        const searchInput = document.querySelector('input[placeholder="Search menu..."]');
        const categorySelect = document.querySelector('select.form-select');
        
        const loadMenu = async (isBackground = false) => {
            try {
                const items = await window.VendorApi.getMenuItems();
                
                // Client-side filtering
                const term = searchInput ? searchInput.value.toLowerCase() : '';
                const cat = categorySelect ? categorySelect.value : 'All Categories';
                
                const filtered = items.filter(item => {
                    const matchName = item.name.toLowerCase().includes(term) || (item.description && item.description.toLowerCase().includes(term));
                    const matchCat = cat === 'All Categories' || item.category === cat;
                    return matchName && matchCat;
                });

                if (filtered.length === 0) {
                    const emptyHtml = '<tr><td colspan="6" class="text-center text-muted py-4">No menu items found</td></tr>';
                    if (tbody.innerHTML !== emptyHtml) tbody.innerHTML = emptyHtml;
                } else {
                    let html = '';
                    filtered.forEach(item => {
                        const statusBadge = item.isAvailable 
                            ? '<span class="badge bg-success">Available</span>' 
                            : '<span class="badge bg-danger">Unavailable</span>';
                        
                        const actionBtnClass = item.isAvailable ? 'btn-outline-danger' : 'btn-outline-success';
                        const actionBtnIcon = item.isAvailable ? 'bi-x-circle' : 'bi-check-circle';
                        const actionBtnTitle = item.isAvailable ? 'Mark Unavailable' : 'Mark Available';

                        const imgHtml = item.imageUrl 
                            ? <img src="" alt="" class="rounded" style="width: 40px; height: 40px; object-fit: cover;">
                            : <div class="rounded bg-light d-flex align-items-center justify-content-center text-muted" style="width: 40px; height: 40px;"><i class="bi bi-image"></i></div>;

                        html += 
                            <tr>
                                <td></td>
                                <td>
                                    <div class="fw-bold"></div>
                                    <div class="small text-muted text-truncate" style="max-width: 200px;" title=""></div>
                                </td>
                                <td></td>
                                <td class="fw-bold text-accent">RM </td>
                                <td></td>
                                <td>
                                    <div class="btn-group">
                                        <button class="btn btn-sm  toggle-avail-btn" data-id="" title="">
                                            <i class="bi "></i>
                                        </button>
                                        <button class="btn btn-sm btn-outline-secondary edit-btn" data-id="" title="Edit Item" data-bs-toggle="modal" data-bs-target="#addItemModal">
                                            <i class="bi bi-pencil"></i>
                                        </button>
                                        <button class="btn btn-sm btn-outline-danger delete-btn" data-id="" title="Delete Item">
                                            <i class="bi bi-trash"></i>
                                        </button>
                                    </div>
                                </td>
                            </tr>
                        ;
                    });
                    
                    if (tbody.innerHTML !== html) {
                        tbody.innerHTML = html;
                        
                        // Re-bind events because HTML was overwritten
                        document.querySelectorAll('.toggle-avail-btn').forEach(btn => {
                            btn.addEventListener('click', async (e) => {
                                const id = e.currentTarget.dataset.id;
                                btn.disabled = true;
                                await window.VendorApi.toggleMenuItemAvailability(id);
                                loadMenu(true);
                            });
                        });

                        document.querySelectorAll('.delete-btn').forEach(btn => {
                            btn.addEventListener('click', async (e) => {
                                if (confirm('Are you sure you want to delete this menu item?')) {
                                    const id = e.currentTarget.dataset.id;
                                    btn.disabled = true;
                                    await window.VendorApi.deleteMenuItem(id);
                                    loadMenu(true);
                                }
                            });
                        });

                        document.querySelectorAll('.edit-btn').forEach(btn => {
                            btn.addEventListener('click', (e) => {
                                const id = e.currentTarget.dataset.id;
                                const item = items.find(i => i.id == id);
                                if(item) {
                                    document.getElementById('itemId').value = item.id;
                                    document.getElementById('itemName').value = item.name;
                                    document.getElementById('itemCategory').value = item.category;
                                    document.getElementById('itemPrice').value = item.price;
                                    document.getElementById('itemStock').value = item.stock;
                                    document.getElementById('itemDesc').value = item.description || '';
                                    document.querySelector('#addItemModal .modal-title').textContent = 'Edit Menu Item';
                                }
                            });
                        });
                    }
                }
            } catch (e) {
                if (!isBackground) console.error("Failed to load menu", e);
            } finally {
                document.documentElement.style.visibility = 'visible';
            }
        };

        if (searchInput) searchInput.addEventListener('input', () => loadMenu(false));
        if (categorySelect) categorySelect.addEventListener('change', () => loadMenu(false));

        await loadMenu(false);
        setInterval(() => loadMenu(true), 15000); // Background poll for stock/availability changes

        // Modal reset on Add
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
                    if (itemId) await window.VendorApi.updateMenuItem(itemId, formData);
                    else await window.VendorApi.addMenuItem(formData);
                    
                    const modal = bootstrap.Modal.getInstance(document.getElementById('addItemModal'));
                    if(modal) modal.hide();
                    addItemForm.reset();
                    await loadMenu(false);
                } finally {
                    btn.disabled = false;
                    btn.textContent = origText;
                }
            });
        }
    }

    // ---------------------------------------------------------
    // PAGE: ORDERS (Kanban Board)
    // ---------------------------------------------------------
    if (document.getElementById("ordersBoard")) {
        const pendingCol = document.getElementById("colPending");
        const preparingCol = document.getElementById("colPreparing");
        const readyCol = document.getElementById("colReady");

        const loadOrders = async (isBackground = false) => {
            try {
                // Fetch ONLY active orders to keep Kanban light, sorting by oldest first naturally fits kitchen queue
                const result = await window.VendorApi.getOrders(1, 100, '', 'Active', 'date', false); 
                const orders = result.data;
                
                // Track HTML chunks to update without thrashing
                let pendingHtml = '';
                let preparingHtml = '';
                let readyHtml = '';

                let pCount = 0, prCount = 0, rCount = 0;

                const createOrderCardHtml = (order) => {
                    let actionBtn = '';
                    if(order.status === 'Pending') {
                        actionBtn = <button class="btn btn-pos btn-pos-primary w-100 mt-2 transition-status-btn" data-id="" data-next="Preparing">Accept & Prepare</button>;
                    } else if(order.status === 'Preparing') {
                        actionBtn = <button class="btn btn-pos btn-success w-100 mt-2 transition-status-btn" data-id="" data-next="Ready">Mark Ready</button>;
                    } else if (order.status === 'Ready') {
                        actionBtn = <button class="btn btn-pos btn-dark w-100 mt-2 transition-status-btn" data-id="" data-next="Completed">Complete (Handed Over)</button>;
                    }

                    let itemsHtml = order.items.map(i => <div class="order-ticket-item d-flex justify-content-between mb-1"><span>x </span><span>RM </span></div>).join('');

                    return 
                        <div class="order-ticket mb-3 shadow-sm border-0">
                            <div class="order-ticket-header d-flex justify-content-between align-items-center mb-2">
                                <span class="order-ticket-id fw-bold fs-5">#</span>
                                <span class="order-ticket-time text-muted small"><i class="bi bi-clock"></i> </span>
                            </div>
                            <div class="mb-3"><span class="badge bg-light text-dark border p-2"><i class="bi bi-geo-alt"></i> Table </span></div>
                            <div class="order-ticket-items border-top pt-2"></div>
                            <div class="order-ticket-total d-flex justify-content-between fw-bold mt-2 pt-2 border-top">
                                <span>Total</span>
                                <span class="text-accent">RM </span>
                            </div>
                            
                        </div>
                    ;
                };

                orders.forEach(order => {
                    if (order.status === 'Pending') { pendingHtml += createOrderCardHtml(order); pCount++; }
                    else if (order.status === 'Preparing') { preparingHtml += createOrderCardHtml(order); prCount++; }
                    else if (order.status === 'Ready') { readyHtml += createOrderCardHtml(order); rCount++; }
                });

                if(pendingHtml === '') pendingHtml = '<div class="text-center text-muted p-4 bg-light rounded border">No pending orders</div>';
                if(preparingHtml === '') preparingHtml = '<div class="text-center text-muted p-4 bg-light rounded border">No preparing orders</div>';
                if(readyHtml === '') readyHtml = '<div class="text-center text-muted p-4 bg-light rounded border">No ready orders</div>';

                if(pendingCol.innerHTML !== pendingHtml) pendingCol.innerHTML = pendingHtml;
                if(preparingCol.innerHTML !== preparingHtml) preparingCol.innerHTML = preparingHtml;
                if(readyCol.innerHTML !== readyHtml) readyCol.innerHTML = readyHtml;

                document.getElementById("badgePending").textContent = pCount;
                document.getElementById("badgePreparing").textContent = prCount;
                document.getElementById("badgeReady").textContent = rCount;

                // Bind events to new HTML
                document.querySelectorAll('.transition-status-btn').forEach(btn => {
                    btn.addEventListener('click', async (e) => {
                        const id = e.currentTarget.dataset.id;
                        const nextStatus = e.currentTarget.dataset.next;
                        e.currentTarget.disabled = true;
                        e.currentTarget.textContent = 'Updating...';
                        await window.VendorApi.updateOrderStatus(id, nextStatus);
                        await loadOrders(false);
                    });
                });

            } catch (e) {
                if (!isBackground) console.error("Failed to load orders", e);
            } finally {
                document.documentElement.style.visibility = 'visible';
            }
        };

        await loadOrders(false);
        setInterval(() => loadOrders(true), 8000); // 8 second background poll for Kanban

        const refreshBtn = document.querySelector('button[onclick="location.reload()"]');
        if (refreshBtn) {
            refreshBtn.removeAttribute('onclick');
            refreshBtn.addEventListener('click', () => {
                refreshBtn.innerHTML = '<i class="bi bi-arrow-clockwise"></i> Refreshing...';
                refreshBtn.disabled = true;
                loadOrders(false).then(() => {
                    refreshBtn.innerHTML = '<i class="bi bi-arrow-clockwise"></i> Refresh';
                    refreshBtn.disabled = false;
                });
            });
        }
    }
});
