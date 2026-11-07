document.addEventListener("DOMContentLoaded", async () => {

    // HTML & Attribute Escaping Helpers to prevent XSS
    function escapeHtml(str) {
        if (str === null || str === undefined) return '';
        return String(str)
            .replace(/&/g, '&amp;')
            .replace(/</g, '&lt;')
            .replace(/>/g, '&gt;')
            .replace(/"/g, '&quot;')
            .replace(/'/g, '&#39;');
    }

    function escapeAttr(str) {
        if (str === null || str === undefined) return '';
        return String(str)
            .replace(/&/g, '&amp;')
            .replace(/"/g, '&quot;')
            .replace(/'/g, '&#39;')
            .replace(/</g, '&lt;')
            .replace(/>/g, '&gt;');
    }

    function sanitizeUrl(url) {
        if (!url) return '';
        const trimmed = String(url).trim();
        if (trimmed.startsWith('//') || trimmed.startsWith('/\\')) return '';
        if (trimmed.startsWith('/')) return trimmed;
        if (trimmed.startsWith('https://')) return trimmed;
        if (/^data:image\/(png|jpe?g|webp|gif);base64,[A-Za-z0-9+/=]+$/i.test(trimmed)) return trimmed;
        return '';
    }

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
        // ---------------------------------------------------------
    // PAGE: DASHBOARD
    // ---------------------------------------------------------
    const dashboardStats = document.getElementById("dashboardStats");
    if (dashboardStats) {
                let lastStats = null;
        const searchInput = document.getElementById("dashboardSearch");
        let dashSortBy = 'time';
        let dashSortDesc = true;

        // Sorting logic
        document.querySelectorAll(".sortable-header").forEach(th => {
            th.addEventListener("click", () => {
                const sortKey = th.getAttribute("data-sort");
                if (dashSortBy === sortKey) {
                    dashSortDesc = !dashSortDesc;
                } else {
                    dashSortBy = sortKey;
                    dashSortDesc = false;
                }

                // Update icons
                document.querySelectorAll(".sortable-header i").forEach(i => {
                    i.className = "bi bi-arrow-down-up ms-1 text-muted small";
                });

                const icon = th.querySelector("i");
                if (icon) {
                    icon.className = dashSortDesc ? "bi bi-arrow-down ms-1 small" : "bi bi-arrow-up ms-1 small";
                }

                renderDashboardOrders();
            });
        });

        const renderDashboardOrders = () => {
            if (!lastStats || !lastStats.recentOrders) return;
            const tbody = document.getElementById("recentOrdersTbody");
            if (!tbody) return;

            let term = searchInput ? searchInput.value.toLowerCase() : '';
            let filtered = lastStats.recentOrders.filter(o =>
                o.orderId.toString().includes(term) || o.status.toLowerCase().includes(term)
            );

            filtered.sort((a, b) => {
                let vA = a[dashSortBy];
                let vB = b[dashSortBy];
                if (dashSortBy === 'time') { vA = new Date('1970/01/01 ' + a.time); vB = new Date('1970/01/01 ' + b.time); }
                if (dashSortBy === 'id') { vA = a.orderId; vB = b.orderId; }
                if (dashSortBy === 'total') { vA = a.vendorTotal; vB = b.vendorTotal; }
                if (vA < vB) return dashSortDesc ? 1 : -1;
                if (vA > vB) return dashSortDesc ? -1 : 1;
                return 0;
            });

            if (filtered.length === 0) {
                const emptyHtml = '<tr><td colspan="4" class="text-center py-4 text-muted">No orders found</td></tr>';
                if (tbody.innerHTML !== emptyHtml) tbody.innerHTML = emptyHtml;
            } else {
                                let html = '';
                filtered.forEach(o => {
                    let badge = 'bg-secondary';
                    if (o.status === 'Preparing') badge = 'bg-info text-dark';
                    if (o.status === 'Ready') badge = 'bg-success';
                    if (o.status === 'Completed') badge = 'bg-dark';

                    html += `
                        <tr>
                            <td class="fw-bold ps-4">#${escapeHtml(o.orderId)}</td>
                            <td><span class="badge ${badge}">${escapeHtml(o.status)}</span></td>
                            <td class="text-accent fw-bold">RM ${Number(o.vendorTotal || 0).toFixed(2)}</td>
                            <td class="text-muted small pe-4">${escapeHtml(o.time)}</td>
                        </tr>
                    `;
                });
                if (tbody.innerHTML !== html) tbody.innerHTML = html;
            }
        };;

        if (searchInput) {
            searchInput.addEventListener('input', renderDashboardOrders);
        }

        const loadDashboardStats = async (isBackground = false) => {
            try {
                const stats = await window.VendorApi.getDashboardStats();
                lastStats = stats;

                const nameEls = document.querySelectorAll(".vendor-name-display");
                nameEls.forEach(el => el.textContent = stats.vendorName);

                document.getElementById("statTotalOrders").textContent = stats.totalOrders;
                const elRev = document.getElementById("statRevenue");
                if (elRev) elRev.textContent = "RM " + stats.todayRevenue.toFixed(2);

                const elComp = document.getElementById("statCompleted");
                if (elComp) {
                    const completed = stats.completedCount !== undefined ? stats.completedCount : (stats.totalOrders - (stats.pendingCount + stats.preparingCount + stats.readyCount));
                    elComp.textContent = completed > 0 ? completed : 0;
                }

                document.getElementById("statPending").textContent = stats.pendingCount;
                document.getElementById("statPreparing").textContent = stats.preparingCount;
                document.getElementById("statReady").textContent = stats.readyCount;

                renderDashboardOrders();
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
        let currentItems = [];

        // Image Drag and Drop Logic
        const dropZone = document.getElementById("imageDropZone");
        const fileInput = document.getElementById("itemImage");
        const imgPreview = document.getElementById("imagePreview");
        const dropText = document.getElementById("imageDropText");

        const updateImagePreview = (file) => {
            if (file) {
                const reader = new FileReader();
                reader.onload = (e) => {
                    imgPreview.src = e.target.result;
                    imgPreview.classList.remove("d-none");
                    dropText.classList.add("d-none");
                };
                reader.readAsDataURL(file);
            } else {
                imgPreview.src = "";
                imgPreview.classList.add("d-none");
                dropText.classList.remove("d-none");
            }
        };

        if (dropZone && fileInput) {
            dropZone.addEventListener("click", () => fileInput.click());

            fileInput.addEventListener("change", (e) => {
                if (e.target.files.length > 0) {
                    updateImagePreview(e.target.files[0]);
                }
            });

            dropZone.addEventListener("dragover", (e) => {
                e.preventDefault();
                dropZone.classList.add("bg-light");
            });

            dropZone.addEventListener("dragleave", (e) => {
                e.preventDefault();
                dropZone.classList.remove("bg-light");
            });

            dropZone.addEventListener("drop", (e) => {
                e.preventDefault();
                dropZone.classList.remove("bg-light");
                if (e.dataTransfer.files.length > 0) {
                    fileInput.files = e.dataTransfer.files;
                    updateImagePreview(e.dataTransfer.files[0]);
                }
            });
        }


        // --- CUSTOMIZATION LOGIC ---
        const customizationsContainer = document.getElementById("customizationSectionsContainer");
        const btnAddSection = document.getElementById("btnAddSection");

        const PRESETS = {
            spiciness: { name: "Spiciness", options: [{name: "No Spicy"}, {name: "Less Spicy"}, {name: "Normal Spicy"}] },
            sauce: { name: "Sauce", options: [{name: "No Sauce"}, {name: "Sauce on Side"}, {name: "Extra Sauce"}] },
            vegetables: { name: "Vegetables", options: [{name: "No Vegetables"}, {name: "Normal Vegetables"}] },
            ice: { name: "Ice", options: [{name: "No Ice"}, {name: "Less Ice"}, {name: "Normal Ice"}] },
            sugar: { name: "Sugar", options: [{name: "No Sugar"}, {name: "Less Sugar"}, {name: "Normal Sugar"}] }
        };

        const renderCustomizations = (sections) => {
            customizationsContainer.innerHTML = '';

            const safeSections = sections || [];
            if (typeof PRESETS !== 'undefined') {
                document.querySelectorAll('.btnAddPreset').forEach(btn => {
                    const presetKey = btn.getAttribute('data-preset');
                    const presetData = PRESETS[presetKey];
                    if (presetData) {
                        const isSelected = safeSections.some(sec => sec.name === presetData.name);
                        if (isSelected) {
                            btn.classList.remove('btn-outline-secondary');
                            btn.classList.add('btn-primary');
                            btn.innerHTML = `<i class="bi bi-check"></i> ${presetData.name}`;
                        } else {
                            btn.classList.remove('btn-primary');
                            btn.classList.add('btn-outline-secondary');
                            btn.innerHTML = `<i class="bi bi-plus"></i> ${presetData.name}`;
                        }
                    }
                });
            }

            if(!sections || sections.length === 0) return;
            sections.forEach((s, sIdx) => {
                const sectionEl = document.createElement("div");
                sectionEl.className = "border rounded p-2 bg-light customization-section";

                let optionsHtml = '';
                s.options.forEach((o, oIdx) => {
                    optionsHtml += `
                        <div class="d-flex gap-2 mb-2 customization-option">
                            <input type="text" class="form-control form-control-sm opt-name" value="${escapeAttr(o.name)}" placeholder="Option name (e.g. Less Spicy)" required>
                            <button type="button" class="btn btn-sm btn-outline-danger btnRemoveOption"><i class="bi bi-x"></i></button>
                        </div>
                    `;
                });

                sectionEl.innerHTML = `
                    <div class="d-flex justify-content-between align-items-center mb-2">
                        <input type="text" class="form-control form-control-sm fw-bold sec-name" value="${escapeAttr(s.name)}" placeholder="Section Name (e.g. Spiciness)" required style="max-width: 200px;">
                        <div>
                            <button type="button" class="btn btn-sm btn-outline-secondary py-0 px-2 btnAddOption"><i class="bi bi-plus"></i> Option</button>
                            <button type="button" class="btn btn-sm btn-outline-danger py-0 px-2 btnRemoveSection"><i class="bi bi-trash"></i></button>
                        </div>
                    </div>
                    <div class="options-container ps-3 border-start">
                        ${optionsHtml}
                    </div>
                `;
                customizationsContainer.appendChild(sectionEl);
            });


        };

        const getCustomizationsData = () => {
            const sections = [];
            document.querySelectorAll(".customization-section").forEach(secEl => {
                const secName = secEl.querySelector(".sec-name").value.trim();
                if(!secName) return;
                const opts = [];
                secEl.querySelectorAll(".customization-option").forEach(optEl => {
                    const optName = optEl.querySelector(".opt-name").value.trim();
                    if(optName) opts.push({ name: optName });
                });
                if(opts.length > 0) sections.push({ name: secName, options: opts });
            });
            return sections;
        };

        if(btnAddSection) {
            btnAddSection.addEventListener("click", () => {
                const current = getCustomizationsData();
                current.push({ name: "", options: [{ name: "" }] });
                renderCustomizations(current);
            });
        }


        document.querySelectorAll('.btnAddPreset').forEach(btn => {
            btn.addEventListener('click', (e) => {
                const presetKey = e.currentTarget.getAttribute('data-preset');
                const presetData = PRESETS[presetKey];
                if (presetData) {
                    const current = getCustomizationsData();
                    const existingIndex = current.findIndex(sec => sec.name === presetData.name);

                    if (existingIndex !== -1) {
                        // Already exists, remove it (toggle off)
                        current.splice(existingIndex, 1);
                    } else {
                        // Doesn't exist, add it (toggle on)
                        current.push(JSON.parse(JSON.stringify(presetData)));
                    }
                    renderCustomizations(current);
                }
            });
        });


        if(customizationsContainer) {
            customizationsContainer.addEventListener("click", (e) => {
                const btnAddOpt = e.target.closest(".btnAddOption");
                if(btnAddOpt) {
                    const current = getCustomizationsData();
                    const secIndex = Array.from(customizationsContainer.children).indexOf(btnAddOpt.closest(".customization-section"));
                    current[secIndex].options.push({ name: "" });
                    renderCustomizations(current);
                    return;
                }
                const btnRemoveOpt = e.target.closest(".btnRemoveOption");
                if(btnRemoveOpt) {
                    const current = getCustomizationsData();
                    const secEl = btnRemoveOpt.closest(".customization-section");
                    const secIndex = Array.from(customizationsContainer.children).indexOf(secEl);
                    const optIndex = Array.from(secEl.querySelector(".options-container").children).indexOf(btnRemoveOpt.closest(".customization-option"));
                    current[secIndex].options.splice(optIndex, 1);
                    renderCustomizations(current);
                    return;
                }
                const btnRemoveSec = e.target.closest(".btnRemoveSection");
                if(btnRemoveSec) {
                    const current = getCustomizationsData();
                    const secIndex = Array.from(customizationsContainer.children).indexOf(btnRemoveSec.closest(".customization-section"));
                    current.splice(secIndex, 1);
                    renderCustomizations(current);
                    return;
                }
            });
        }
        // --- END CUSTOMIZATION LOGIC ---

        window.openEditModal = (item) => {

            document.getElementById("itemId").value = item.id;
            document.getElementById("itemName").value = item.name;
            document.getElementById("itemCategory").value = item.category;
            document.getElementById("itemDesc").value = item.description || '';
            document.getElementById("itemPrice").value = item.price;
            document.getElementById("itemStock").value = (item.stock ?? item.stockQuantity ?? 10);

            updateImagePreview(null);
            if(fileInput) fileInput.value = '';

            if (item.img) {
                imgPreview.src = item.img;
                imgPreview.classList.remove("d-none");
                dropText.classList.add("d-none");
            }

            if (item.modifiers) {
                renderCustomizations(item.modifiers);
            } else {
                renderCustomizations([]);
            }

            document.querySelector('#addItemModal .modal-title').textContent = 'Edit Menu Item';
            const modal = bootstrap.Modal.getOrCreateInstance(document.getElementById('addItemModal'));
            modal.show();
        };

        window.openDeleteModal = (id) => {
            document.getElementById("deleteItemId").value = id;
            const modal = bootstrap.Modal.getOrCreateInstance(document.getElementById('deleteItemModal'));
            modal.show();
        };

        const confirmDeleteBtn = document.getElementById("confirmDeleteBtn");
        if (confirmDeleteBtn) {
            confirmDeleteBtn.addEventListener("click", async () => {
                const id = document.getElementById("deleteItemId").value;
                const modal = bootstrap.Modal.getOrCreateInstance(document.getElementById('deleteItemModal'));
                confirmDeleteBtn.disabled = true;
                confirmDeleteBtn.textContent = "Deleting...";

                try {
                    await window.VendorApi.deleteMenuItem(id);
                    await loadMenu(true);
                    modal.hide();
                } catch (err) {
                    alert(err.message || 'Failed to delete menu item');
                } finally {
                    confirmDeleteBtn.disabled = false;
                    confirmDeleteBtn.textContent = "Delete";
                }
            });
        }

        const loadMenu = async (isBackground = false) => {
            try {
                const items = await window.VendorApi.getMenuItems();
                currentItems = items;

                // Client-side filtering
                const term = searchInput ? searchInput.value.toLowerCase() : '';
                const cat = categorySelect ? categorySelect.value : 'All Categories';

                const filtered = items.filter(item => {
                    const matchName = item.name.toLowerCase().includes(term) || (item.description && item.description.toLowerCase().includes(term));
                    const matchCat = cat === 'All Categories' || item.category === cat;
                    return matchName && matchCat;
                });

                if (filtered.length === 0) {
                    const emptyHtml = '<tr><td colspan="7" class="text-center text-muted py-4">No menu items found</td></tr>';
                    if (tbody.innerHTML !== emptyHtml) tbody.innerHTML = emptyHtml;
                } else {
                    let html = '';
                    filtered.forEach(item => {
                        const statusBadge = item.isAvailable
                            ? '<span class="badge bg-success">Available</span>'
                            : '<span class="badge bg-secondary">Unavailable</span>';

                        const safeName = escapeHtml(item.name);
                        const safeAttrTitle = escapeAttr(item.name);
                        const safeImg = item.img ? escapeAttr(sanitizeUrl(item.img)) : '';
                        const imgTag = safeImg ? `<img src="${safeImg}" alt="${safeAttrTitle}" class="rounded" style="width: 40px; height: 40px; object-fit: cover;">` : '<div class="rounded bg-light" style="width: 40px; height: 40px;"></div>';
                        const safeId = escapeAttr(item.id);

                        html += `
                            <tr>
                                <td class="ps-4">${imgTag}</td>
                                <td>
                                    <div class="fw-bold">${safeName}</div>
                                    <div class="small text-muted text-truncate" style="max-width: 250px;">${escapeHtml(item.description || '')}</div>
                                </td>
                                <td><span class="badge bg-light text-dark border">${escapeHtml(item.category || '')}</span></td>
                                <td class="fw-bold text-accent">RM ${Number(item.price || 0).toFixed(2)}</td>
                                <td>${Number(item.stock ?? item.stockQuantity ?? 0)}</td>
                                <td>${statusBadge}</td>
                                <td class="pe-4">
                                    <button class="btn btn-sm btn-outline-secondary me-1 toggle-avail-btn" data-id="${safeId}" title="Toggle Availability">
                                        <i class="bi bi-power"></i>
                                    </button>
                                    <button class="btn btn-sm btn-outline-primary me-1 edit-btn" data-id="${safeId}" title="Edit Item">
                                        <i class="bi bi-pencil"></i>
                                    </button>
                                    <button class="btn btn-sm btn-outline-danger delete-btn" data-id="${safeId}" title="Delete Item">
                                        <i class="bi bi-trash"></i>
                                    </button>
                                </td>
                            </tr>
                        `;
                    });
                    if (tbody.innerHTML !== html) {
                        tbody.innerHTML = html;
                    }
                }
            } catch (err) {
                if (!isBackground) console.error("Error loading menu:", err);
            } finally {
                document.documentElement.style.visibility = 'visible';
            }
        };

        // Event Delegation for Table Buttons
        tbody.addEventListener('click', async (e) => {
            const toggleBtn = e.target.closest('.toggle-avail-btn');
            if (toggleBtn) {
                const id = toggleBtn.getAttribute('data-id');
                await window.VendorApi.toggleMenuItemAvailability(id);
                loadMenu(true);
                return;
            }

            const editBtn = e.target.closest('.edit-btn');
            if (editBtn) {
                const id = parseInt(editBtn.getAttribute('data-id'));
                const item = currentItems.find(i => i.id === id);
                if(item) window.openEditModal(item);
                return;
            }

            const deleteBtn = e.target.closest('.delete-btn');
            if (deleteBtn) {
                const id = parseInt(deleteBtn.getAttribute('data-id'));
                window.openDeleteModal(id);
                return;
            }
        });

        if (searchInput) searchInput.addEventListener('input', () => loadMenu(false));
        if (categorySelect) categorySelect.addEventListener('change', () => loadMenu(false));

        const addItemForm = document.getElementById('addItemForm');
        if (addItemForm) {
            addItemForm.addEventListener('submit', async (e) => {
                e.preventDefault();
                const btn = e.target.querySelector('button[type="submit"]');
                const origText = btn.textContent;
                btn.disabled = true;
                btn.textContent = 'Saving...';

                try {
                    const id = document.getElementById("itemId").value;
                    const name = document.getElementById("itemName").value;
                    const cat = document.getElementById("itemCategory").value;
                    const desc = document.getElementById("itemDesc").value;
                    const price = document.getElementById("itemPrice").value;
                    const stock = document.getElementById("itemStock").value;
                    const stockNum = parseInt(stock, 10);
                    if (isNaN(stockNum) || stockNum < 0 || stockNum > 100) {
                        alert("Stock quantity must be between 0 and 100.");
                        btn.disabled = false;
                        btn.textContent = origText;
                        return;
                    }
                    const imgFile = document.getElementById("itemImage").files[0];
                    const customConfig = JSON.stringify(getCustomizationsData());

                    const fd = new FormData();
                    fd.append('Name', name);
                    fd.append('Category', cat);
                    fd.append('Description', desc);
                    fd.append('Price', price);
                    fd.append('Stock', stock);
                    if (imgFile) fd.append('Image', imgFile);
                    if (customConfig) fd.append('CustomizationConfig', customConfig);

                    if (id) {
                        const existingItem = currentItems.find(i => i.id === parseInt(id));
                        fd.append('IsAvailable', existingItem ? existingItem.isAvailable : false);
                        await window.VendorApi.updateMenuItem(id, fd);
                    } else {
                        fd.append('IsAvailable', true);
                        await window.VendorApi.addMenuItem(fd);
                    }

                    const modal = bootstrap.Modal.getInstance(document.getElementById('addItemModal'));
                    modal.hide();
                    addItemForm.reset();
                    updateImagePreview(null);

                    await loadMenu(true);
                } catch (err) {
                    alert(err.message || 'Failed to save menu item');
                } finally {
                    btn.disabled = false;
                    btn.textContent = origText;
                }
            });
        }

        // Reset modal on close
        const addItemModalEl = document.getElementById('addItemModal');
        if (addItemModalEl) {
            addItemModalEl.addEventListener('hidden.bs.modal', () => {
                addItemForm.reset();
                document.getElementById("itemId").value = "";
                document.querySelector('#addItemModal .modal-title').textContent = 'Add New Menu Item';
                updateImagePreview(null);
                renderCustomizations([]);
            });
        }

        await loadMenu();

        setInterval(() => {
            loadMenu(true);
        }, 8000);
    }

    // PAGE: ORDERS (Kanban Board & List View)
    // ---------------------------------------------------------
    if (document.getElementById("ordersBoard")) {
        // --- KANBAN BOARD ---
        const pendingCol = document.getElementById("colPending");
        const preparingCol = document.getElementById("colPreparing");
        const readyCol = document.getElementById("colReady");

        // Event delegation for kanban buttons
        document.getElementById("kanban").addEventListener('click', async (e) => {
            const btnEl = e.target.closest('.transition-status-btn');
            if (!btnEl) return;

            const id = btnEl.getAttribute('data-id');
            const nextStatus = btnEl.getAttribute('data-next');
            btnEl.disabled = true;
            btnEl.textContent = 'Updating...';

            try {
                await window.VendorApi.updateOrderStatus(id, nextStatus);
                await loadKanbanOrders(true);
                if (document.getElementById("list").classList.contains("active")) {
                    await loadListOrders(true);
                }
            } catch (err) {
                alert(err.message || 'Failed to update order status');
                btnEl.disabled = false;
                btnEl.textContent = 'Retry';
            }
        });

        const loadKanbanOrders = async (isBackground = false) => {
            try {
                const result = await window.VendorApi.getOrders(1, 100, '', 'Active', 'date', true);
                const orders = result.data;

                let pendingHtml = '';
                let preparingHtml = '';
                let readyHtml = '';
                let pCount = 0, prCount = 0, rCount = 0;

                const createOrderCardHtml = (order) => {
                    let actionBtn = '';
                    const safeOrderId = escapeAttr(order.id || order.orderId);
                    if(order.status === 'Pending') {
                        actionBtn = `<button class="btn btn-pos btn-pos-primary w-100 mt-2 transition-status-btn" data-id="${safeOrderId}" data-next="Preparing">Accept & Prepare</button>`;
                    } else if(order.status === 'Preparing') {
                        actionBtn = `<button class="btn btn-pos btn-success w-100 mt-2 transition-status-btn" data-id="${safeOrderId}" data-next="Ready">Mark Ready</button>`;
                    } else if (order.status === 'Ready') {
                        actionBtn = `<button class="btn btn-pos btn-dark w-100 mt-2 transition-status-btn" data-id="${safeOrderId}" data-next="Completed">Complete (Handed Over)</button>`;
                    }
                    let itemsHtml = (order.items || []).map(i => {
                        let extras = [];
                        if (i.customizations) extras.push(`<div class="small text-muted fst-italic ms-3">Config: ${escapeHtml(i.customizations)}</div>`);
                        if (i.notes) extras.push(`<div class="small text-danger ms-3"><i class="bi bi-chat-left-text me-1"></i>${escapeHtml(i.notes)}</div>`);
                        const qty = Number(i.qty || i.quantity || 1);
                        const priceVal = i.subtotal ? Number(i.subtotal) : i.price ? (Number(i.price) * qty) : 0;
                        return `
                        <div class="mb-2">
                            <div class="order-ticket-item d-flex justify-content-between mb-1">
                                <span>${escapeHtml(i.name)} x ${qty}</span>
                                <span>RM ${priceVal.toFixed(2)}</span>
                            </div>
                            ${extras.join('')}
                        </div>`;
                    }).join('');
                    return `
                        <div class="order-ticket mb-3 shadow-sm border-0">
                            <div class="order-ticket-header d-flex justify-content-between align-items-center mb-2">
                                <span class="order-ticket-id fw-bold fs-5">#${escapeHtml(order.orderId)}</span>
                                <span class="order-ticket-time text-muted small"><i class="bi bi-clock"></i> ${escapeHtml(order.time)}</span>
                            </div>
                            <div class="mb-3"><span class="badge bg-light text-dark border p-2"><i class="bi bi-geo-alt"></i> ${order.tableNumber && order.tableNumber.toLowerCase() === 'takeaway' ? 'Takeaway' : 'Table ' + escapeHtml(order.tableNumber)}</span></div>
                            <div class="order-ticket-items border-top pt-2">${itemsHtml}</div>
                            ${order.isMember ? `
                            <div class="order-ticket-pricing mt-2 pt-2 border-top">
                                <div class="d-flex justify-content-between small text-muted">
                                    <span>Gross Total</span>
                                    <span>RM ${Number(order.grossTotal !== undefined ? order.grossTotal : order.vendorTotal || 0).toFixed(2)}</span>
                                </div>
                                <div class="d-flex justify-content-between small text-success">
                                    <span>Member Discount (10%)</span>
                                    <span>-RM ${Number(order.discountAmount || 0).toFixed(2)}</span>
                                </div>
                                <div class="text-end text-muted fst-italic mb-1" style="font-size: 0.72rem;">
                                    *Absorbed by Food Court
                                </div>
                                <div class="d-flex justify-content-between fw-bold pt-1 border-top">
                                    <span>Customer Pays</span>
                                    <span class="text-accent">RM ${Number(order.customerPays !== undefined ? order.customerPays : order.vendorTotal || 0).toFixed(2)}</span>
                                </div>
                                <div class="d-flex justify-content-between small fw-bold text-success pt-1">
                                    <span>Vendor Earnings (100%)</span>
                                    <span>RM ${Number(order.grossTotal !== undefined ? order.grossTotal : order.vendorTotal || 0).toFixed(2)}</span>
                                </div>
                                ${order.paymentMethod === 'cash' ? `
                                <div class="alert alert-warning py-1 px-2 mt-2 mb-0 small text-center fw-bold">
                                    <i class="bi bi-cash-stack me-1"></i>Collect from Customer: RM ${Number(order.customerPays !== undefined ? order.customerPays : order.vendorTotal || 0).toFixed(2)}
                                </div>` : ''}
                            </div>
                            ` : `
                            <div class="order-ticket-pricing mt-2 pt-2 border-top">
                                <div class="d-flex justify-content-between fw-bold">
                                    <span>Total</span>
                                    <span class="text-accent">RM ${Number(order.vendorTotal || 0).toFixed(2)}</span>
                                </div>
                                <div class="d-flex justify-content-between small text-muted pt-1">
                                    <span>Vendor Earnings</span>
                                    <span class="fw-bold text-success">RM ${Number(order.vendorTotal || 0).toFixed(2)}</span>
                                </div>
                                ${order.paymentMethod === 'cash' ? `
                                <div class="alert alert-warning py-1 px-2 mt-2 mb-0 small text-center fw-bold">
                                    <i class="bi bi-cash-stack me-1"></i>Collect from Customer: RM ${Number(order.vendorTotal || 0).toFixed(2)}
                                </div>` : ''}
                            </div>
                            `}
                            ${actionBtn}
                        </div>
                    `;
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
            } catch (err) {
                if (!isBackground) console.error("Error loading Kanban orders:", err);
            } finally {
                document.documentElement.style.visibility = 'visible';
            }
        };

        // --- LIST VIEW ---
        let listPage = 1;
        let listSortBy = 'id';
        let listSortDesc = true;

        const loadListOrders = async (isBackground = false) => {
            try {
                const search = document.getElementById("orderSearchInput").value;
                const status = document.getElementById("orderStatusSelect").value;

                const result = await window.VendorApi.getOrders(listPage, 20, search, status, listSortBy, listSortDesc);
                const tbody = document.getElementById("allOrdersTbody");

                if (result.data.length === 0) {
                    const emptyHtml = '<tr><td colspan="6" class="text-center py-4 text-muted">No orders found</td></tr>';
                    if (tbody.innerHTML !== emptyHtml) tbody.innerHTML = emptyHtml;
                } else {
                    let html = '';
                    result.data.forEach(o => {
                        let badge = 'bg-secondary';
                        if (o.status === 'Pending') badge = 'bg-warning text-dark';
                        if (o.status === 'Preparing') badge = 'bg-info text-dark';
                        if (o.status === 'Ready') badge = 'bg-success';
                        if (o.status === 'Completed') badge = 'bg-dark';

                        let itemsHtmlList = (o.items || []).map(i => {
                            let text = `${Number(i.qty || i.quantity || 1)}x ${i.name || ''}`;
                            if (i.customizations) text += ` (${i.customizations})`;
                            if (i.notes) text += ` [${i.notes}]`;
                            return text;
                        }).join(', ');
                        let itemsStr = itemsHtmlList;

                        html += `
                            <tr>
                                <td class="fw-bold ps-4">#${escapeHtml(o.orderId)}</td>
                                <td>
                                    <div>${escapeHtml(new Date(o.created).toLocaleDateString())}</div>
                                    <div class="small text-muted">${escapeHtml(o.time)}</div>
                                </td>
                                <td>${escapeHtml(o.tableNumber)}</td>
                                <td><div class="text-truncate" style="max-width: 200px;" title="${escapeAttr(itemsStr)}">${escapeHtml(itemsStr)}</div></td>
                                <td>
                                    ${o.isMember ? `
                                    <div class="fw-bold text-dark">Gross: RM ${Number(o.grossTotal !== undefined ? o.grossTotal : o.vendorTotal || 0).toFixed(2)}</div>
                                    <div class="small text-success">10% Disc: -RM ${Number(o.discountAmount || 0).toFixed(2)} <span class="badge bg-light text-muted border" style="font-size:0.65rem">FC Absorbed</span></div>
                                    <div class="small fw-bold text-accent">Customer Pays: RM ${Number(o.customerPays !== undefined ? o.customerPays : o.vendorTotal || 0).toFixed(2)}</div>
                                    <div class="small text-muted">Vendor Earnings: <span class="text-success fw-bold">RM ${Number(o.grossTotal !== undefined ? o.grossTotal : o.vendorTotal || 0).toFixed(2)}</span></div>
                                    ${o.paymentMethod === 'cash' ? `<div class="badge bg-warning text-dark mt-1"><i class="bi bi-cash-stack me-1"></i>Collect: RM ${Number(o.customerPays !== undefined ? o.customerPays : o.vendorTotal || 0).toFixed(2)}</div>` : ''}
                                    ` : `
                                    <div class="fw-bold text-accent">RM ${Number(o.vendorTotal || 0).toFixed(2)}</div>
                                    <div class="small text-muted">Vendor Earnings: <span class="text-success fw-bold">RM ${Number(o.vendorTotal || 0).toFixed(2)}</span></div>
                                    ${o.paymentMethod === 'cash' ? `<div class="badge bg-warning text-dark mt-1"><i class="bi bi-cash-stack me-1"></i>Collect: RM ${Number(o.vendorTotal || 0).toFixed(2)}</div>` : ''}
                                    `}
                                </td>
                                <td class="pe-4"><span class="badge ${badge}">${escapeHtml(o.status)}</span></td>
                            </tr>
                        `;
                    });
                    if (tbody.innerHTML !== html) tbody.innerHTML = html;
                }

                const curPage = result.pagination ? result.pagination.currentPage : (result.page || 1);
                const totPages = result.pagination ? result.pagination.totalPages : (result.totalPages || 1);
                const totItems = result.pagination ? result.pagination.totalItems : (result.totalItems || 0);

                const pagText = `Page ${curPage} of ${totPages} (${totItems} total orders)`;
                if (document.getElementById("ordersPaginationInfo").textContent !== pagText) {
                    document.getElementById("ordersPaginationInfo").textContent = pagText;
                }
                document.getElementById("btnPrevPage").disabled = curPage <= 1;
                document.getElementById("btnNextPage").disabled = curPage >= totPages;

            } catch (err) {
                if (!isBackground) console.error("Error loading list orders:", err);
            }
        };

        document.getElementById("orderSearchInput").addEventListener('input', () => { listPage = 1; loadListOrders(false); });
        document.getElementById("orderStatusSelect").addEventListener('change', () => { listPage = 1; loadListOrders(false); });

        document.getElementById("btnPrevPage").addEventListener('click', () => { if(listPage > 1) { listPage--; loadListOrders(false); } });
        document.getElementById("btnNextPage").addEventListener('click', () => { listPage++; loadListOrders(false); });

        document.querySelectorAll('.sortable-list-header').forEach(th => {
            th.addEventListener('click', () => {
                const sortKey = th.getAttribute('data-sort');
                if (listSortBy === sortKey) {
                    listSortDesc = !listSortDesc;
                } else {
                    listSortBy = sortKey;
                    listSortDesc = sortKey === 'id' || sortKey === 'date';
                }

                document.querySelectorAll('.sortable-list-header i').forEach(icon => icon.className = 'bi bi-arrow-down-up ms-1 text-muted small');
                const icon = th.querySelector('i');
                if (icon) icon.className = listSortDesc ? 'bi bi-arrow-down ms-1 small' : 'bi bi-arrow-up ms-1 small';

                listPage = 1;
                loadListOrders(false);
            });
        });

        // Initialize both
        await loadKanbanOrders(false);
        await loadListOrders(false);

        // Tab switch listeners to refresh on navigation
        const listTabBtn = document.getElementById('list-tab');
        if (listTabBtn) {
            listTabBtn.addEventListener('shown.bs.tab', () => {
                loadListOrders(false);
            });
        }
        const kanbanTabBtn = document.getElementById('kanban-tab');
        if (kanbanTabBtn) {
            kanbanTabBtn.addEventListener('shown.bs.tab', () => {
                loadKanbanOrders(false);
            });
        }

        // Active tab polling (avoid re-rendering list while user is typing in search)
        setInterval(() => {
            const isListActive = document.getElementById("list")?.classList.contains("active");
            if (isListActive) {
                const searchInput = document.getElementById("orderSearchInput");
                if (document.activeElement !== searchInput) {
                    loadListOrders(true);
                }
            } else {
                loadKanbanOrders(true);
            }
        }, 3000);

        // Handle incoming dashboard link with status
        const urlParams = new URLSearchParams(window.location.search);
        const filterStatus = urlParams.get('status');
        if (filterStatus) {
            // Pre-fill list tab filter as well
            const sel = document.getElementById("orderStatusSelect");
            if (sel) {
                sel.value = filterStatus;
                loadListOrders(false);
            }

            // Switch to List View tab automatically
            const listTabEl = document.getElementById('list-tab');
            if (listTabEl) {
                const listTab = new bootstrap.Tab(listTabEl);
                listTab.show();
            }
        }
    }
});

// Password visibility toggle helper
document.addEventListener('click', (e) => {
    const btn = e.target.closest('.btnTogglePassword');
    if (!btn) return;
    const targetSel = btn.getAttribute('data-target');
    const input = targetSel ? document.querySelector(targetSel) : null;
    if (!input) return;
    const isPassword = input.type === 'password';
    input.type = isPassword ? 'text' : 'password';
    const icon = btn.querySelector('i');
    if (icon) {
        icon.className = isPassword ? 'bi bi-eye-slash' : 'bi bi-eye';
    }
});
