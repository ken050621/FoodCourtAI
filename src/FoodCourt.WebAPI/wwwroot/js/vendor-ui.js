// vendor-ui.js
document.addEventListener("DOMContentLoaded", async function() {
    
    // Auth Check
    if (!window.location.pathname.includes("login.html")) {
        MockApi.requireAuth();
        
        // Vendor Name Population
        const stats = await MockApi.getDashboardStats();
        document.querySelectorAll(".vendor-name-display").forEach(el => el.textContent = stats.vendorName);
    }

    // Logout Handling
    const logoutBtns = document.querySelectorAll(".btnLogout");
    logoutBtns.forEach(btn => {
        btn.addEventListener("click", async () => {
            await MockApi.logout();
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
                await MockApi.login(username, password);
                window.location.href = "/vendor/dashboard.html";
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
        const stats = await MockApi.getDashboardStats();
        
        document.getElementById("statTotalOrders").textContent = stats.totalOrders;
        document.getElementById("statPending").textContent = stats.pendingCount;
        document.getElementById("statPreparing").textContent = stats.preparingCount;
        document.getElementById("statReady").textContent = stats.readyCount;
        document.getElementById("statRevenue").textContent = "RM " + stats.todayRevenue.toFixed(2);

        // Load recent orders table
        const recentOrdersBody = document.getElementById("recentOrdersBody");
        if (recentOrdersBody) {
            const orders = await MockApi.getOrders();
            if (orders.length === 0) {
                recentOrdersBody.innerHTML = '<tr><td colspan="5" class="text-center text-muted">No recent orders.</td></tr>';
            } else {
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
                        <td>RM ${order.total.toFixed(2)}</td>
                        <td><span class="badge ${badgeClass}">${order.status}</span></td>
                    `;
                    recentOrdersBody.appendChild(tr);
                });
            }
        }
    }

    // ---------------------------------------------------------
    // PAGE: MENU
    // ---------------------------------------------------------
    const menuTableBody = document.getElementById("menuTableBody");
    if (menuTableBody) {
        const loadMenu = async () => {
            const items = await MockApi.getMenuItems();
            menuTableBody.innerHTML = '';
            
            if(items.length === 0) {
                menuTableBody.innerHTML = '<tr><td colspan="6" class="text-center text-muted">No menu items found.</td></tr>';
                return;
            }

            items.forEach(item => {
                const tr = document.createElement('tr');
                tr.innerHTML = `
                    <td class="fw-bold">${item.name} <br><small class="text-muted fw-normal">${item.description}</small></td>
                    <td><span class="badge bg-light text-dark border">${item.category || 'Mains'}</span></td>
                    <td>RM ${item.price.toFixed(2)}</td>
                    <td>${item.stock}</td>
                    <td>
                        <div class="form-check form-switch m-0">
                            <input class="form-check-input toggle-availability" type="checkbox" data-id="${item.id}" ${item.isAvailable ? 'checked' : ''}>
                        </div>
                    </td>
                    <td>
                        <button class="btn btn-sm btn-outline-secondary py-0 px-2" title="Edit"><i class="bi bi-pencil"></i></button>
                    </td>
                `;
                menuTableBody.appendChild(tr);
            });

            document.querySelectorAll('.toggle-availability').forEach(toggle => {
                toggle.addEventListener('change', async (e) => {
                    const id = parseInt(e.target.getAttribute('data-id'));
                    await MockApi.toggleMenuItemAvailability(id);
                });
            });
        };

        await loadMenu();

        const addItemForm = document.getElementById("addItemForm");
        if(addItemForm) {
            addItemForm.addEventListener("submit", async (e) => {
                e.preventDefault();
                const newItem = {
                    name: document.getElementById("itemName").value,
                    category: document.getElementById("itemCategory").value,
                    description: document.getElementById("itemDesc").value,
                    price: parseFloat(document.getElementById("itemPrice").value),
                    stock: parseInt(document.getElementById("itemStock").value),
                    isAvailable: true
                };
                
                await MockApi.addMenuItem(newItem);
                const modal = bootstrap.Modal.getInstance(document.getElementById('addItemModal'));
                modal.hide();
                addItemForm.reset();
                await loadMenu();
            });
        }
    }

    // ---------------------------------------------------------
    // PAGE: ORDERS
    // ---------------------------------------------------------
    if (document.getElementById("ordersBoard")) {
        const loadOrders = async () => {
            const orders = await MockApi.getOrders();
            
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
                    await MockApi.updateOrderStatus(id, nextStatus);
                    loadOrders();
                });
            });
        };

        await loadOrders();
    }
});
