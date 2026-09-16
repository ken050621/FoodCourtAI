import re

with open("src/FoodCourt.WebAPI/wwwroot/admin/members.html", "r", encoding="utf-8") as f:
    content = f.read()

# I will regex replace everything inside <main> and <script> so I don't rely on exact string matches
main_regex = re.compile(r'<main class="main-content">.*?</main>', re.DOTALL)
script_regex = re.compile(r'<script>\s*document\.addEventListener\("DOMContentLoaded".*?</script>', re.DOTALL)
modals_regex = re.compile(r'<!-- Create Vendor Modal -->.*?<!-- Confirm Delete Modal -->.*?</div>\s*</div>\s*</div>', re.DOTALL)
title_regex = re.compile(r'<title>.*?</title>')
nav_active_regex = re.compile(r'<a href="/admin/members\.html" class="nav-link">')
nav_inactive_regex = re.compile(r'<a href="/admin/vendors\.html" class="nav-link active">')


new_title = "<title>Member Management - FoodCourt AI</title>"
content = title_regex.sub(new_title, content)

content = nav_active_regex.sub('<a href="/admin/members.html" class="nav-link active">', content)
content = nav_inactive_regex.sub('<a href="/admin/vendors.html" class="nav-link">', content)

new_main = """<main class="main-content">
            <div class="d-flex justify-content-between align-items-end mb-4">
                <div>
                    <h3 class="m-0 fw-bold">Member Management</h3>
                    <div class="text-muted small">View registered customers and their order history</div>
                </div>
            </div>

            <div class="card shadow-sm border-0 mb-4">
                <div class="card-body p-0">
                    <div class="table-responsive">
                        <table class="table table-hover align-middle mb-0" id="membersTable">
                            <thead class="table-light">
                                <tr>
                                    <th class="ps-4">ID</th>
                                    <th>Username</th>
                                    <th>Registration Date</th>
                                    <th>Total Orders</th>
                                    <th>Total Spending</th>
                                    <th class="text-end pe-4">Actions</th>
                                </tr>
                            </thead>
                            <tbody>
                                <tr>
                                    <td colspan="6" class="text-center py-5 text-muted">
                                        <div class="spinner-border text-accent mb-3" role="status"></div>
                                        <div>Loading members...</div>
                                    </td>
                                </tr>
                            </tbody>
                        </table>
                    </div>
                </div>
            </div>
        </main>
        
        <!-- Member Order History Modal -->
        <div class="modal fade" id="memberOrdersModal" tabindex="-1">
            <div class="modal-dialog modal-lg modal-dialog-centered modal-dialog-scrollable">
                <div class="modal-content border-0 shadow">
                    <div class="modal-header border-bottom-0 pb-0">
                        <h5 class="modal-title fw-bold">Order History - <span id="historyUsername" class="text-accent"></span></h5>
                        <button type="button" class="btn-close" data-bs-dismiss="modal"></button>
                    </div>
                    <div class="modal-body p-4 pt-3">
                        <div id="memberOrdersContainer">
                            <!-- Populated by JS -->
                        </div>
                    </div>
                </div>
            </div>
        </div>"""

content = main_regex.sub(new_main, content)
content = modals_regex.sub('', content)

new_script = """<script>
        document.addEventListener("DOMContentLoaded", async () => {
            const res = await fetch('/api/auth/me');
            if (!res.ok) {
                window.location.replace('/admin/login.html');
                return;
            }
            const data = await res.json();
            if (data.role !== 'Admin') {
                window.location.replace('/');
                return;
            }
            
            const adminNameEl = document.getElementById('adminName');
            if (adminNameEl) adminNameEl.textContent = data.username;
            
            await loadMembers();
        });

        const btnLogout = document.querySelector('.btnLogout');
        if (btnLogout) {
            btnLogout.addEventListener('click', async () => {
                await fetch('/api/auth/logout', { method: 'POST' });
                window.location.replace('/admin/login.html');
            });
        }

        async function loadMembers() {
            try {
                const res = await fetch('/api/admin/members');
                if (!res.ok) throw new Error("Failed to load members");
                const members = await res.json();
                
                const tbody = document.querySelector('#membersTable tbody');
                tbody.innerHTML = '';
                
                if (members.length === 0) {
                    tbody.innerHTML = `<tr><td colspan="6" class="text-center py-4 text-muted">No members found.</td></tr>`;
                    return;
                }
                
                members.forEach(m => {
                    const tr = document.createElement('tr');
                    tr.innerHTML = `
                        <td class="ps-4">#${m.userId}</td>
                        <td class="fw-bold">${m.username}</td>
                        <td>${new Date(m.createdAt).toLocaleDateString()}</td>
                        <td><span class="badge bg-secondary">${m.totalOrders}</span></td>
                        <td class="fw-bold text-accent">RM ${m.totalSpending.toFixed(2)}</td>
                        <td class="text-end pe-4">
                            <button class="btn btn-sm btn-outline-primary" onclick="viewOrders(${m.userId}, '${m.username}')">
                                <i class="bi bi-receipt"></i> View Orders
                            </button>
                        </td>
                    `;
                    tbody.appendChild(tr);
                });
            } catch (err) {
                console.error(err);
                document.querySelector('#membersTable tbody').innerHTML = `<tr><td colspan="6" class="text-center py-4 text-danger">Failed to load members.</td></tr>`;
            }
        }

        async function viewOrders(userId, username) {
            document.getElementById('historyUsername').textContent = username;
            const container = document.getElementById('memberOrdersContainer');
            container.innerHTML = `
                <div class="text-center py-5 text-muted">
                    <div class="spinner-border text-accent mb-3" role="status"></div>
                    <div>Loading orders...</div>
                </div>
            `;
            
            const modal = new bootstrap.Modal(document.getElementById('memberOrdersModal'));
            modal.show();
            
            try {
                const res = await fetch(`/api/admin/members/${userId}/orders`);
                if (!res.ok) throw new Error("Failed to load orders");
                const orders = await res.json();
                
                if (orders.length === 0) {
                    container.innerHTML = `<div class="text-center text-muted py-4">No orders found for this member.</div>`;
                    return;
                }
                
                container.innerHTML = '';
                orders.forEach(order => {
                    const date = new Date(order.createdAt).toLocaleString();
                    let itemsHtml = order.items.map(i => `
                        <div class="d-flex justify-content-between small mb-1">
                            <span>${i.qty}x ${i.name} <span class="text-muted">(${i.vendorName})</span></span>
                            <span class="fw-bold">RM ${i.subtotal.toFixed(2)}</span>
                        </div>
                    `).join('');

                    const badgeClass = order.paymentStatus === 'Paid' ? 'bg-success' : 'bg-warning text-dark';
                    
                    const card = `
                        <div class="card shadow-sm border-0 rounded-4 mb-3 bg-light">
                            <div class="card-body p-3">
                                <div class="d-flex justify-content-between align-items-center mb-2 border-bottom pb-2">
                                    <div>
                                        <div class="fw-bold">Order #${order.id} <span class="badge ${badgeClass} ms-2">${order.paymentStatus}</span></div>
                                        <div class="text-muted small">${date}</div>
                                    </div>
                                    <div class="text-end">
                                        <div class="fw-bold text-accent fs-5">RM ${order.total.toFixed(2)}</div>
                                    </div>
                                </div>
                                <div>
                                    ${itemsHtml}
                                </div>
                            </div>
                        </div>
                    `;
                    container.innerHTML += card;
                });
            } catch (err) {
                console.error(err);
                container.innerHTML = `<div class="alert alert-danger">Failed to load orders.</div>`;
            }
        }
    </script>"""

content = script_regex.sub(new_script, content)

# I should also make sure no other weird admin-ui or vendor-ui scripts interfere.
# Like <script src="/js/admin-ui.js"></script>. That might be okay as long as it doesn't target #membersTable blindly.

with open("src/FoodCourt.WebAPI/wwwroot/admin/members.html", "w", encoding="utf-8") as f:
    f.write(content)

print("members.html rebuilt completely")
