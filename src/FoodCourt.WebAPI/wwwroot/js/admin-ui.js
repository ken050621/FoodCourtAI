// admin-ui.js
// Client-side logic for the System Administration Module

const AdminApi = {
    login: async function(username, password) {
        const res = await fetch('/api/auth/login', {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify({ username, password })
        });
        if (!res.ok) {
            const err = await res.json().catch(() => ({}));
            throw new Error(err.message || 'Invalid credentials');
        }
        const data = await res.json();
        
        // Strict client-side check. 
        // Backend also enforces via [Authorize(Roles = "Admin")] on future endpoints.
        if (data.role !== 'Admin') {
            await this.logout();
            throw new Error('Access denied. Administrator privileges required.');
        }
        
        localStorage.setItem("admin_token", "logged_in");
        return data;
    },

    logout: async function() {
        await fetch('/api/auth/logout', { method: 'POST' });
        localStorage.removeItem("admin_token");
        window.location.href = "/admin/login.html";
    },

    checkAuth: async function() {
        if (!localStorage.getItem("admin_token")) {
            window.location.href = "/admin/login.html";
            return null;
        }
        
        const res = await fetch('/api/auth/me');
        if (res.ok) {
            const data = await res.json();
            if (data.role !== 'Admin') {
                this.logout();
                return null;
            }
            return data;
        } else {
            this.logout();
            return null;
        }
    },

    getVendors: async function() {
        const res = await fetch('/api/admin/vendors');
        if (!res.ok) throw new Error('Failed to fetch vendors');
        return await res.json();
    },

    createVendor: async function(data) {
        const res = await fetch('/api/admin/vendors', {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify(data)
        });
        if (!res.ok) {
            const err = await res.json().catch(() => ({}));
            throw new Error(err.message || 'Failed to create vendor');
        }
        return await res.json();
    },

    updateVendor: async function(id, data) {
        const res = await fetch(`/api/admin/vendors/${id}`, {
            method: 'PUT',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify(data)
        });
        if (!res.ok) {
            const err = await res.json().catch(() => ({}));
            throw new Error(err.message || 'Failed to update vendor');
        }
        return await res.json();
    },

    deleteVendor: async function(id) {
        const res = await fetch(`/api/admin/vendors/${id}`, { method: 'DELETE' });
        if (!res.ok) {
            const err = await res.json().catch(() => ({}));
            throw new Error(err.message || 'Failed to delete vendor');
        }
        return await res.json();
    },

    getDailyReport: async function(startDate, endDate) {
        const params = new URLSearchParams();
        if (startDate) params.append('startDate', startDate);
        if (endDate) params.append('endDate', endDate);
        
        const res = await fetch(`/api/admin/reports/daily?${params.toString()}`);
        if (!res.ok) {
            const err = await res.json().catch(() => ({}));
            throw new Error(err.message || 'Failed to fetch daily report');
        }
        return await res.json();
    },

    getMonthlyReport: async function(startDate, endDate) {
        const params = new URLSearchParams();
        if (startDate) params.append('startDate', startDate);
        if (endDate) params.append('endDate', endDate);
        
        const res = await fetch(`/api/admin/reports/monthly?${params.toString()}`);
        if (!res.ok) {
            const err = await res.json().catch(() => ({}));
            throw new Error(err.message || 'Failed to fetch monthly report');
        }
        return await res.json();
    },

    getTables: async function() {
        const res = await fetch('/api/table');
        if (!res.ok) throw new Error('Failed to fetch tables');
        return await res.json();
    },

    generateQr: async function(tableNumber) {
        const res = await fetch(`/api/table/${tableNumber}/generate-qr`, { method: 'POST' });
        if (!res.ok) {
            const err = await res.json().catch(() => ({}));
            throw new Error(err.message || 'Failed to generate QR');
        }
        return await res.json();
    },

    getAiRules: async function() {
        const res = await fetch('/api/admin/ai/rules');
        if (!res.ok) throw new Error('Failed to fetch AI rules');
        return await res.json();
    },

    runAiTraining: async function() {
        const res = await fetch('/api/admin/ai/train', { method: 'POST' });
        if (!res.ok) {
            const err = await res.json().catch(() => ({}));
            throw new Error(err.message || 'Failed to run training');
        }
        return await res.json();
    },

    getMetrics: async function() {
        const res = await fetch('/api/admin/dashboard/metrics');
        if (!res.ok) throw new Error('Failed to fetch metrics');
        return await res.json();
    }
};

document.addEventListener('DOMContentLoaded', async () => {
    // 1. Login Form Handling
    const loginForm = document.getElementById("adminLoginForm");
    if (loginForm) {
        loginForm.addEventListener("submit", async (e) => {
            e.preventDefault();
            const btn = document.getElementById("btnLogin");
            const errBox = document.getElementById("loginError");
            btn.disabled = true;
            btn.textContent = "Authenticating...";
            errBox.classList.add("d-none");

            try {
                await AdminApi.login(
                    document.getElementById("username").value,
                    document.getElementById("password").value
                );
                window.location.href = "/admin/dashboard.html";
            } catch (err) {
                errBox.textContent = err.message;
                errBox.classList.remove("d-none");
                btn.disabled = false;
                btn.textContent = "Login";
            }
        });
    }

    // 2. Dashboard Auth Protection & Profile Loading
    const adminNameDisplay = document.getElementById("adminNameDisplay");
    if (adminNameDisplay) {
        const user = await AdminApi.checkAuth();
        if (user) {
            adminNameDisplay.textContent = user.username;
        }

        // Fetch metrics if we are on dashboard
        const metricVendors = document.getElementById("metricVendors");
        if (metricVendors) {
            try {
                const metrics = await AdminApi.getMetrics();
                metricVendors.textContent = metrics.totalVendors;
                document.getElementById("metricTables").textContent = metrics.totalTables;
                document.getElementById("metricAiRules").textContent = metrics.totalAiRules;
                document.getElementById("metricRevenue").textContent = "RM " + metrics.totalRevenue.toFixed(2);
            } catch (err) {
                console.error("Could not load metrics", err);
            }
        }
    }

    // 3. Logout Handling
    const logoutBtn = document.getElementById("btnLogout");
    if (logoutBtn) {
        logoutBtn.addEventListener('click', () => AdminApi.logout());
    }

    // 4. Tables Management
    const tablesTbody = document.getElementById("tablesTbody");
    if (tablesTbody) {
        const loadTables = async () => {
            try {
                const tables = await AdminApi.getTables();
                if (tables.length === 0) {
                    tablesTbody.innerHTML = '<tr><td colspan="3" class="text-center text-muted">No tables generated yet.</td></tr>';
                    return;
                }
                tablesTbody.innerHTML = tables.map(t => `
                    <tr>
                        <td class="fw-bold">${t.id}</td>
                        <td>Table ${t.tableNumber}</td>
                        <td class="text-end">
                            ${t.qrCodeImage ? `<img src="${t.qrCodeImage}" alt="QR" width="60" class="border p-1 bg-white">` : '<span class="text-muted small">None</span>'}
                        </td>
                    </tr>
                `).join('');
            } catch (err) {
                tablesTbody.innerHTML = `<tr><td colspan="3" class="text-danger">Error: ${err.message}</td></tr>`;
            }
        };

        await loadTables();

        const qrForm = document.getElementById("generateQrForm");
        qrForm.addEventListener('submit', async (e) => {
            e.preventDefault();
            const btn = qrForm.querySelector('button[type="submit"]');
            const orig = btn.textContent;
            btn.disabled = true;
            btn.textContent = "Generating...";
            
            try {
                const result = await AdminApi.generateQr(document.getElementById("newTableNumber").value);
                
                const qrResult = document.getElementById("qrResult");
                document.getElementById("qrImage").src = result.qrCodeImage;
                document.getElementById("qrUrl").textContent = result.url;
                qrResult.classList.remove("d-none");
                
                await loadTables();
            } catch (err) {
                alert("Failed to generate QR: " + err.message);
            } finally {
                btn.disabled = false;
                btn.textContent = orig;
            }
        });
    }

    // 5. AI Engine Management
    const rulesTbody = document.getElementById("rulesTbody");
    if (rulesTbody) {
        const loadRules = async () => {
            try {
                const rules = await AdminApi.getAiRules();
                if (rules.length === 0) {
                    rulesTbody.innerHTML = '<tr><td colspan="6" class="text-center text-muted">No rules generated yet. Run training to generate.</td></tr>';
                    return;
                }
                rulesTbody.innerHTML = rules.map(r => `
                    <tr>
                        <td>${r.id}</td>
                        <td class="fw-bold">${r.antecedent}</td>
                        <td><i class="bi bi-arrow-right text-muted"></i></td>
                        <td class="fw-bold">${r.consequent}</td>
                        <td><span class="badge bg-success">Lift: ${r.lift.toFixed(2)}</span></td>
                        <td>Conf: ${(r.confidence * 100).toFixed(0)}%</td>
                    </tr>
                `).join('');
            } catch (err) {
                rulesTbody.innerHTML = `<tr><td colspan="6" class="text-danger">Error: ${err.message}</td></tr>`;
            }
        };

        await loadRules();

        const btnTrain = document.getElementById("btnRunTraining");
        const logBox = document.getElementById("trainingLog");
        if (btnTrain) {
            btnTrain.addEventListener('click', async () => {
                const orig = btnTrain.innerHTML;
                btnTrain.disabled = true;
                btnTrain.innerHTML = '<span class="spinner-border spinner-border-sm" role="status" aria-hidden="true"></span> Training...';
                logBox.classList.add("d-none");
                
                try {
                    const result = await AdminApi.runAiTraining();
                    logBox.textContent = result.log;
                    logBox.classList.remove("d-none", "alert-danger");
                    logBox.classList.add("alert-success");
                    await loadRules();
                } catch (err) {
                    logBox.textContent = err.message;
                    logBox.classList.remove("d-none", "alert-success");
                    logBox.classList.add("alert-danger");
                } finally {
                    btnTrain.disabled = false;
                    btnTrain.innerHTML = orig;
                }
            });
        }
    }
});
