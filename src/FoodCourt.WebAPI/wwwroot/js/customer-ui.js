// customer-ui.js
// Handles DOM manipulation and UI rendering for the Customer Prototype.

document.addEventListener("DOMContentLoaded", async function() {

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

    // QR Code / Table Scanned Logic
    const urlParams = new URLSearchParams(window.location.search);
    const tableParam = urlParams.get('table');
    if (tableParam && tableParam.trim() !== '') {
        if (tableParam.length <= 20) {
            localStorage.setItem('scanned_table', tableParam.trim());
        }
    }

    // Update Cart Badge globally
    const updateCartBadge = () => {
        const cart = CustomerApi.getCart();
        const count = cart.reduce((sum, item) => sum + item.qty, 0);
        document.querySelectorAll('.cart-badge').forEach(badge => {
            badge.textContent = count;
            badge.style.display = count > 0 ? 'inline-block' : 'none';
        });
    };
    updateCartBadge();

    // ---------------------------------------------------------
    // UNIFIED PAGE: HOME & MENU
    // ---------------------------------------------------------
    const unifiedMenuContainer = document.getElementById("unifiedMenuContainer");
    if (unifiedMenuContainer) {

        let allFoodItems = [];
        let itemModalInstance = null;
        let currentSelectedItem = null;
        let currentSelectedQty = 1;

        let comboModalInstance = null;
        let currentComboItem1 = null;
        let currentComboItem2 = null;

        // Init modal
        const modalEl = document.getElementById('itemModal');
        if (modalEl) {
            itemModalInstance = new bootstrap.Modal(modalEl);

            const notesField = document.getElementById('itemModalNotes');
            const charCounter = document.getElementById('notesCharCounter');
            if (notesField && charCounter) {
                notesField.addEventListener('input', () => {
                    charCounter.textContent = `${notesField.value.length} / 250`;
                });
            }

            document.getElementById('itemModalQtyMinus').addEventListener('click', () => {
                if (currentSelectedQty > 1) {
                    currentSelectedQty--;
                    updateModalDisplay();
                }
            });
            document.getElementById('itemModalQtyPlus').addEventListener('click', () => {
                if (currentSelectedItem && typeof currentSelectedItem.stock === 'number') {
                    const existingCart = CustomerApi.getCart();
                    const currentInCart = existingCart.filter(i => String(i.id) === String(currentSelectedItem.id)).reduce((sum, i) => sum + (Number(i.qty) || 0), 0);
                    const maxAddable = Math.max(0, currentSelectedItem.stock - currentInCart);
                    if (currentSelectedQty < maxAddable) {
                        currentSelectedQty++;
                    }
                } else {
                    currentSelectedQty++;
                }
                updateModalDisplay();
            });

            document.getElementById('btnModalAddToCart').addEventListener('click', () => {
                if (currentSelectedItem) {
                    let textNotes = document.getElementById('itemModalNotes').value.trim();

                    let selectedMods = [];
                    document.querySelectorAll('.modifier-radio:checked').forEach(radio => {
                        selectedMods.push(`${radio.getAttribute('data-section')}: ${radio.value}`);
                    });

                    let customizationsStr = selectedMods.length > 0 ? selectedMods.join(', ') : '';

                    let finalTitleSuffix = [];
                    if(customizationsStr) finalTitleSuffix.push(customizationsStr);
                    if(textNotes) finalTitleSuffix.push(textNotes);

                    let cartItem = { ...currentSelectedItem };
                    if (finalTitleSuffix.length > 0) {
                        cartItem.name = cartItem.name + ` (${finalTitleSuffix.join(' | ')})`;
                    }

                    cartItem.notes = textNotes;
                    cartItem.customizations = customizationsStr;

                    const cartBefore = CustomerApi.getCart();

                    // Bulletproof matching (Number coercion + alternative fields)
                    const currentInCart = cartBefore.filter(i => String(i.id) === String(currentSelectedItem.id)).reduce((sum, i) => sum + (Number(i.qty) || 0), 0);

                    const rawStock = Number(currentSelectedItem.stock);
                    const stock = isNaN(rawStock) ? 0 : rawStock;
                    const remaining = Math.max(0, stock - currentInCart);
                    const reqQty = Number(currentSelectedQty) || 0;

                    if (reqQty <= 0) return;

                    let itemsToAdd = reqQty;
                    let showWarning = false;
                    let warningMsg = '';

                    if (currentInCart >= stock) {
                        itemsToAdd = 0;
                        showWarning = true;
                        warningMsg = `You already have the maximum available quantity (${stock}) in your cart.`;
                    } else if (reqQty > remaining) {
                        itemsToAdd = 0;
                        showWarning = true;
                        warningMsg = `Only ${remaining} more can be added. Please reduce the quantity to ${remaining}.`;
                    }

                    if (itemsToAdd > 0) {
                        for (let i = 0; i < itemsToAdd; i++) {
                            CustomerApi.addToCart(cartItem);
                        }
                        updateCartBadge();
                        if (window.renderRecommendations) {
                            window.renderRecommendations();
                        }
                    }

                    if (showWarning) {
                        try {
                            let container = document.getElementById('toast-container');
                            if (!container) {
                                container = document.createElement('div');
                                container.id = 'toast-container';
                                container.className = 'position-fixed bottom-0 end-0 p-3';
                                container.style.zIndex = '1100';
                                document.body.appendChild(container);
                            }

                            const toastHtml = `
                                <div class="toast align-items-center text-bg-danger border-0 show" role="alert">
                                    <div class="d-flex">
                                        <div class="toast-body fw-bold">${warningMsg}</div>
                                        <button type="button" class="btn-close btn-close-white me-2 m-auto" onclick="this.parentElement.parentElement.remove()"></button>
                                    </div>
                                </div>
                            `;
                            const temp = document.createElement('div');
                            temp.innerHTML = toastHtml;
                            const toastEl = temp.firstElementChild;
                            container.appendChild(toastEl);
                            setTimeout(() => { if (toastEl && toastEl.parentElement) toastEl.remove(); }, 3000);
                        } catch (e) {
                            console.error("Toast error", e);
                        }
                        return; // CRITICAL: Stop execution here
                    }

                    const originalHtml = document.getElementById('btnModalAddToCart').innerHTML;
                    document.getElementById('btnModalAddToCart').innerHTML = '<i class="bi bi-check2"></i> Added';

                    setTimeout(() => {
                        itemModalInstance.hide();
                        document.getElementById('btnModalAddToCart').innerHTML = originalHtml;
                        if (currentSelectedItem && currentSelectedItem.category !== 'Beverage' && window.showDrinkRecommendation) {
                            window.showDrinkRecommendation(currentSelectedItem.id);
                        }
                    }, 500);
                }
            });
        }

        // Init Combo Modal
        const comboModalEl = document.getElementById('comboModal');
        if (comboModalEl) {
            comboModalInstance = new bootstrap.Modal(comboModalEl);

            const btnAddCombo = document.getElementById('btnModalAddCombo');
            if (btnAddCombo) {
                btnAddCombo.addEventListener('click', async () => {
                    if (!currentComboItem1 || !currentComboItem2) return;

                    const warningEl = document.getElementById('comboModalWarning');
                    if (warningEl) warningEl.classList.add('d-none');

                    const cartBefore = CustomerApi.getCart();

                    // Validate stock for Item 1
                    const inCart1 = cartBefore.filter(i => String(i.id) === String(currentComboItem1.id)).reduce((s, i) => s + (Number(i.qty) || 0), 0);
                    const stock1 = typeof currentComboItem1.stock === 'number' ? currentComboItem1.stock : 999;
                    if (inCart1 + 1 > stock1) {
                        if (warningEl) {
                            warningEl.textContent = `Sorry, ${currentComboItem1.name} has only ${stock1} available (${inCart1} already in your cart).`;
                            warningEl.classList.remove('d-none');
                        }
                        return;
                    }

                    // Validate stock for Item 2
                    const inCart2 = cartBefore.filter(i => String(i.id) === String(currentComboItem2.id)).reduce((s, i) => s + (Number(i.qty) || 0), 0);
                    const stock2 = typeof currentComboItem2.stock === 'number' ? currentComboItem2.stock : 999;
                    if (inCart2 + 1 > stock2) {
                        if (warningEl) {
                            warningEl.textContent = `Sorry, ${currentComboItem2.name} has only ${stock2} available (${inCart2} already in your cart).`;
                            warningEl.classList.remove('d-none');
                        }
                        return;
                    }

                    // Prevent duplicate additions
                    btnAddCombo.disabled = true;
                    const origBtnHtml = btnAddCombo.innerHTML;
                    btnAddCombo.innerHTML = '<span class="spinner-border spinner-border-sm me-2"></span> Adding Combo...';

                    // Collect customizations for Item 1
                    let selectedMods1 = [];
                    document.querySelectorAll('.combo-item1-radio:checked').forEach(r => {
                        selectedMods1.push(`${r.getAttribute('data-section')}: ${r.value}`);
                    });
                    const custStr1 = selectedMods1.join(', ');

                    // Collect customizations for Item 2
                    let selectedMods2 = [];
                    document.querySelectorAll('.combo-item2-radio:checked').forEach(r => {
                        selectedMods2.push(`${r.getAttribute('data-section')}: ${r.value}`);
                    });
                    const custStr2 = selectedMods2.join(', ');

                    const notes = (document.getElementById('comboModalNotes')?.value || '').trim();

                    // Build cart item 1
                    let cartItem1 = { ...currentComboItem1 };
                    let suffix1 = [];
                    if (custStr1) suffix1.push(custStr1);
                    if (notes) suffix1.push(notes);
                    if (suffix1.length > 0) cartItem1.name = `${cartItem1.name} (${suffix1.join(' | ')})`;
                    cartItem1.customizations = custStr1;
                    cartItem1.notes = notes;

                    // Build cart item 2
                    let cartItem2 = { ...currentComboItem2 };
                    let suffix2 = [];
                    if (custStr2) suffix2.push(custStr2);
                    if (notes) suffix2.push(notes);
                    if (suffix2.length > 0) cartItem2.name = `${cartItem2.name} (${suffix2.join(' | ')})`;
                    cartItem2.customizations = custStr2;
                    cartItem2.notes = notes;

                    // Add both items to cart
                    CustomerApi.addToCart(cartItem1);
                    CustomerApi.addToCart(cartItem2);

                    updateCartBadge();

                    btnAddCombo.innerHTML = '<i class="bi bi-check2"></i> Combo Added!';

                    setTimeout(() => {
                        if (comboModalInstance) comboModalInstance.hide();
                        btnAddCombo.disabled = false;
                        btnAddCombo.innerHTML = origBtnHtml;
                        if (window.renderRecommendations) {
                            window.renderRecommendations();
                        }
                    }, 500);
                });
            }
        }

        const updateModalDisplay = () => {
            const btnPlus = document.getElementById('itemModalQtyPlus');
            const btnMinus = document.getElementById('itemModalQtyMinus');
            const btnAdd = document.getElementById('btnModalAddToCart');
            const stockWarning = document.getElementById('stockWarning');

            let maxAddable = Infinity;
            if (currentSelectedItem && typeof currentSelectedItem.stock === 'number') {
                const existingCart = CustomerApi.getCart();
                const currentInCart = existingCart.filter(i => String(i.id) === String(currentSelectedItem.id)).reduce((sum, i) => sum + (Number(i.qty) || 0), 0);
                maxAddable = Math.max(0, currentSelectedItem.stock - currentInCart);

                if (currentSelectedQty > maxAddable) {
                    currentSelectedQty = maxAddable;
                }

                const availableToAdd = currentSelectedItem.stock - currentInCart - currentSelectedQty;

                if (stockWarning) {
                    if (currentSelectedItem.stock === 0) {
                        stockWarning.textContent = `Out of stock`;
                        stockWarning.className = 'text-danger small fw-bold me-3';
                    } else if (maxAddable <= 0) {
                        stockWarning.textContent = `0 available to add`;
                        stockWarning.className = 'text-danger small fw-bold me-3';
                    } else if (availableToAdd <= 0) {
                        stockWarning.textContent = `0 available to add`;
                        stockWarning.className = 'text-danger small fw-bold me-3';
                    } else {
                        stockWarning.textContent = `${availableToAdd} available to add`;
                        stockWarning.className = 'text-muted small fw-bold me-3';
                    }
                    stockWarning.classList.remove('d-none');
                }

                if (btnPlus) btnPlus.disabled = currentSelectedQty >= maxAddable;
            } else {
                if (btnPlus) btnPlus.disabled = false;
            }

            document.getElementById('itemModalQty').textContent = currentSelectedQty;

            if (btnMinus) btnMinus.disabled = currentSelectedQty <= (maxAddable > 0 ? 1 : 0);

            if (btnAdd) {
                if (currentSelectedItem && typeof currentSelectedItem.stock === 'number') {
                    btnAdd.disabled = maxAddable <= 0 || currentSelectedQty <= 0 || currentSelectedQty > maxAddable;
                } else {
                    btnAdd.disabled = currentSelectedQty <= 0;
                }
            }

            const total = (currentSelectedItem.price * currentSelectedQty).toFixed(2);
            document.getElementById('itemModalTotal').textContent = `RM ${total}`;
        };

        const openItemModal = (id) => {
            console.log("openItemModal called with id: " + id);
            currentSelectedItem = allFoodItems.find(i => i.id === id);
            if (!currentSelectedItem) { console.log("currentSelectedItem not found"); return; }
            console.log("currentSelectedItem found: " + currentSelectedItem.name);

            let maxAddable = Infinity;
            if (typeof currentSelectedItem.stock === 'number') {
                const existingCart = CustomerApi.getCart();
                const currentInCart = existingCart.filter(i => String(i.id) === String(currentSelectedItem.id)).reduce((sum, i) => sum + (Number(i.qty) || 0), 0);
                maxAddable = Math.max(0, currentSelectedItem.stock - currentInCart);
            }
            currentSelectedQty = maxAddable > 0 ? 1 : 0;
            document.getElementById('itemModalName').textContent = currentSelectedItem.name;
            document.getElementById('itemModalDesc').textContent = currentSelectedItem.description || '';
            document.getElementById('itemModalPrice').textContent = `RM ${currentSelectedItem.price.toFixed(2)}`;

            const imgContainer = document.getElementById('itemModalImageContainer');
            const imgElement = document.getElementById('itemModalImage');
            if (currentSelectedItem.img) {
                imgElement.src = currentSelectedItem.img;
                imgContainer.classList.remove('d-none');
            } else {
                imgElement.src = '';
                imgContainer.classList.add('d-none');
            }

            const notesField = document.getElementById('itemModalNotes');

            if (notesField) {
                notesField.value = '';
                notesField.placeholder = "Add any additional requests or instructions...";
                const charCounter = document.getElementById('notesCharCounter');
                if (charCounter) charCounter.textContent = '0 / 250';
            }

            const modContainer = document.getElementById('modifiersContainer');
            if (modContainer) {
                modContainer.innerHTML = '';
                if (currentSelectedItem.modifiers && currentSelectedItem.modifiers.length > 0) {
                    modContainer.innerHTML = `<label class="form-label text-muted small fw-bold mb-3">Customizations (Quick Requests)</label>`;

                    currentSelectedItem.modifiers.forEach((mod, sIdx) => {
                        let optionsHtml = '';
                        (mod.options || []).forEach((opt, oIdx) => {
                            const optVal = escapeAttr(opt.name);
                            const modVal = escapeAttr(mod.name);
                            const optLabel = escapeHtml(opt.name);
                            optionsHtml += `
                                <div class="form-check">
                                    <input class="form-check-input modifier-radio" type="radio" name="mod_${sIdx}" id="mod_${sIdx}_${oIdx}" value="${optVal}" data-section="${modVal}">
                                    <label class="form-check-label" for="mod_${sIdx}_${oIdx}">${optLabel}</label>
                                </div>
                            `;
                        });

                        modContainer.innerHTML += `
                            <div>
                                <label class="form-label text-dark small fw-bold mb-2">${escapeHtml(mod.name)}</label>
                                <div class="d-flex flex-wrap gap-3">
                                    ${optionsHtml}
                                </div>
                            </div>
                        `;
                    });

                    // Allow deselecting a modifier option if clicked again
                    modContainer.querySelectorAll('.modifier-radio').forEach(radio => {
                        radio.dataset.wasChecked = radio.checked ? 'true' : 'false';
                        radio.addEventListener('click', function() {
                            if (this.dataset.wasChecked === 'true') {
                                this.checked = false;
                                this.dataset.wasChecked = 'false';
                            } else {
                                modContainer.querySelectorAll(`input[name="${this.name}"]`).forEach(r => r.dataset.wasChecked = 'false');
                                this.dataset.wasChecked = 'true';
                            }
                        });
                    });
                }
            }

            updateModalDisplay();
            console.log("About to call show()");
            itemModalInstance.show();
            console.log("show() called");
        };

        const renderUnifiedMenu = (vendorsData, searchQuery = '') => {
            let finalHtml = '';
            let hasResults = false;

            const term = searchQuery.toLowerCase();

            vendorsData.forEach(v => {
                // filter menu items
                const filteredMenu = v.menu.filter(m =>
                    m.name.toLowerCase().includes(term) ||
                    (m.description && m.description.toLowerCase().includes(term)) ||
                    v.name.toLowerCase().includes(term)
                );

                if (filteredMenu.length === 0) return;
                hasResults = true;

                // Vendor Header
                finalHtml += `
                    <div class="d-flex align-items-center mb-3 mt-4 pt-3 border-top">
                        <h4 class="fw-bold mb-0">${escapeHtml(v.name)}</h4>
                    </div>
                `;

                let menuHtml = '<div class="row g-3">';
                filteredMenu.forEach(item => {
                    const availableClass = item.isAvailable ? '' : 'opacity-50';
                    const itemId = Number(item.id);
                    const onClickAttr = item.isAvailable ? `onclick="window.openItemModal(${itemId})"` : '';
                    const cursorStyle = item.isAvailable ? 'cursor: pointer;' : 'cursor: not-allowed;';
                    const safeItemName = escapeHtml(item.name);
                    const safeAttrTitle = escapeAttr(item.name);
                    const safeImg = item.img ? escapeAttr(sanitizeUrl(item.img)) : '';

                    menuHtml += `
                        <div class="col-12 col-md-6 col-lg-4">
                            <div class="food-card shadow-sm h-100 ${availableClass}" style="${cursorStyle}" ${onClickAttr}>
                                ${safeImg ? `<img src="${safeImg}" class="food-img" alt="${safeAttrTitle}">` : ''}
                                <div class="food-card-body p-3">
                                    <div class="d-flex justify-content-between align-items-start mb-2">
                                        <div class="fw-bold text-dark">${safeItemName}</div>
                                        <div class="text-accent fw-bold">RM${Number(item.price || 0).toFixed(2)}</div>
                                    </div>
                                    <div class="text-muted small">${escapeHtml(item.description || '')}</div>
                                    ${!item.isAvailable ? '<div class="mt-2 badge bg-secondary">Sold Out</div>' : ''}
                                </div>
                            </div>
                        </div>
                    `;
                });
                menuHtml += '</div>';
                finalHtml += menuHtml;
            });

            if (!hasResults) {
                finalHtml = '<div class="text-center text-muted py-5">No matching food or vendors found.</div>';
            }
            if (unifiedMenuContainer.innerHTML !== finalHtml) {
                unifiedMenuContainer.innerHTML = finalHtml;
            }
        };

        // Attach modal opener to window so inline onclick works
        window.openItemModal = openItemModal;

        const openComboModal = async (id1, id2) => {
            currentComboItem1 = allFoodItems.find(i => Number(i.id) === Number(id1));
            currentComboItem2 = allFoodItems.find(i => Number(i.id) === Number(id2));

            if (!currentComboItem1 || !currentComboItem2) {
                console.error("Combo items not found in cache:", id1, id2);
                return;
            }

            const warningEl = document.getElementById('comboModalWarning');
            if (warningEl) {
                warningEl.textContent = '';
                warningEl.classList.add('d-none');
            }

            const notesField = document.getElementById('comboModalNotes');
            if (notesField) notesField.value = '';

            // Populate Item 1
            const badge1 = document.getElementById('comboItem1Badge');
            if (badge1) badge1.textContent = currentComboItem1.category || 'Food';
            document.getElementById('comboItem1Name').textContent = currentComboItem1.name;
            document.getElementById('comboItem1Price').textContent = `RM ${currentComboItem1.price.toFixed(2)}`;

            const stockEl1 = document.getElementById('comboItem1Stock');
            const cart = CustomerApi.getCart();
            const inCart1 = cart.filter(i => String(i.id) === String(currentComboItem1.id)).reduce((s, i) => s + (Number(i.qty) || 0), 0);
            const avail1 = Math.max(0, (currentComboItem1.stock || 0) - inCart1);
            if (stockEl1) {
                stockEl1.textContent = `${avail1} available`;
                stockEl1.className = avail1 <= 0 ? 'small text-danger fw-bold' : 'small text-muted';
            }

            // Populate Item 1 Modifiers
            const mod1Container = document.getElementById('comboItem1Modifiers');
            if (mod1Container) {
                mod1Container.innerHTML = '';
                if (currentComboItem1.modifiers && currentComboItem1.modifiers.length > 0) {
                    currentComboItem1.modifiers.forEach((sec, sIdx) => {
                        let optsHtml = '';
                        (sec.options || []).forEach((opt, oIdx) => {
                            const optVal = escapeAttr(opt.name);
                            const secVal = escapeAttr(sec.name);
                            const optText = escapeHtml(opt.name);
                            const isChecked = '';
                            optsHtml += `
                                <div class="form-check form-check-inline me-2">
                                    <input class="form-check-input combo-item1-radio" type="radio"
                                           name="combo_item1_sec_${sIdx}" id="combo1_${sIdx}_${oIdx}"
                                           value="${optVal}" data-section="${secVal}" ${isChecked}>
                                    <label class="form-check-label small" for="combo1_${sIdx}_${oIdx}">${optText}</label>
                                </div>
                            `;
                        });
                        mod1Container.innerHTML += `
                            <div>
                                <label class="form-label text-dark small fw-bold mb-1">${escapeHtml(sec.name)}</label>
                                <div class="d-flex flex-wrap">${optsHtml}</div>
                            </div>
                        `;
                    });

                    // Allow deselecting a modifier option if clicked again
                    mod1Container.querySelectorAll('.combo-item1-radio').forEach(radio => {
                        radio.dataset.wasChecked = radio.checked ? 'true' : 'false';
                        radio.addEventListener('click', function() {
                            if (this.dataset.wasChecked === 'true') {
                                this.checked = false;
                                this.dataset.wasChecked = 'false';
                            } else {
                                mod1Container.querySelectorAll(`input[name="${this.name}"]`).forEach(r => r.dataset.wasChecked = 'false');
                                this.dataset.wasChecked = 'true';
                            }
                        });
                    });
                } else {
                    mod1Container.innerHTML = '<span class="text-muted small fst-italic">Standard preparation</span>';
                }
            }

            // Populate Item 2
            const badge2 = document.getElementById('comboItem2Badge');
            if (badge2) badge2.textContent = currentComboItem2.category || 'Drink';
            document.getElementById('comboItem2Name').textContent = currentComboItem2.name;
            document.getElementById('comboItem2Price').textContent = `RM ${currentComboItem2.price.toFixed(2)}`;

            const stockEl2 = document.getElementById('comboItem2Stock');
            const inCart2 = cart.filter(i => String(i.id) === String(currentComboItem2.id)).reduce((s, i) => s + (Number(i.qty) || 0), 0);
            const avail2 = Math.max(0, (currentComboItem2.stock || 0) - inCart2);
            if (stockEl2) {
                stockEl2.textContent = `${avail2} available`;
                stockEl2.className = avail2 <= 0 ? 'small text-danger fw-bold' : 'small text-muted';
            }

            // Populate Item 2 Modifiers
            const mod2Container = document.getElementById('comboItem2Modifiers');
            if (mod2Container) {
                mod2Container.innerHTML = '';
                if (currentComboItem2.modifiers && currentComboItem2.modifiers.length > 0) {
                    currentComboItem2.modifiers.forEach((sec, sIdx) => {
                        let optsHtml = '';
                        (sec.options || []).forEach((opt, oIdx) => {
                            const optVal = escapeAttr(opt.name);
                            const secVal = escapeAttr(sec.name);
                            const optText = escapeHtml(opt.name);
                            const isChecked = '';
                            optsHtml += `
                                <div class="form-check form-check-inline me-2">
                                    <input class="form-check-input combo-item2-radio" type="radio"
                                           name="combo_item2_sec_${sIdx}" id="combo2_${sIdx}_${oIdx}"
                                           value="${optVal}" data-section="${secVal}" ${isChecked}>
                                    <label class="form-check-label small" for="combo2_${sIdx}_${oIdx}">${optText}</label>
                                </div>
                            `;
                        });
                        mod2Container.innerHTML += `
                            <div>
                                <label class="form-label text-dark small fw-bold mb-1">${escapeHtml(sec.name)}</label>
                                <div class="d-flex flex-wrap">${optsHtml}</div>
                            </div>
                        `;
                    });

                    // Allow deselecting a modifier option if clicked again
                    mod2Container.querySelectorAll('.combo-item2-radio').forEach(radio => {
                        radio.dataset.wasChecked = radio.checked ? 'true' : 'false';
                        radio.addEventListener('click', function() {
                            if (this.dataset.wasChecked === 'true') {
                                this.checked = false;
                                this.dataset.wasChecked = 'false';
                            } else {
                                mod2Container.querySelectorAll(`input[name="${this.name}"]`).forEach(r => r.dataset.wasChecked = 'false');
                                this.dataset.wasChecked = 'true';
                            }
                        });
                    });
                } else {
                    mod2Container.innerHTML = '<span class="text-muted small fst-italic">Standard preparation</span>';
                }
            }

            // Total price
            const comboTotal = currentComboItem1.price + currentComboItem2.price;
            document.getElementById('comboModalTotal').textContent = `RM ${comboTotal.toFixed(2)}`;

            // Check Member auth for 10% discount banner
            const calloutEl = document.getElementById('comboMemberCallout');
            if (calloutEl) {
                let user = null;
                try { user = await CustomerApi.getMe(); } catch(e) {}
                if (user && user.role === 'Customer') {
                    const discounted = comboTotal * 0.90;
                    calloutEl.innerHTML = `
                        <i class="bi bi-star-fill text-warning me-2"></i>
                        <span>10% Member Discount applies: <strong>RM ${discounted.toFixed(2)}</strong> at checkout!</span>
                    `;
                    calloutEl.classList.remove('d-none');
                    calloutEl.classList.add('d-flex');
                } else {
                    calloutEl.classList.add('d-none');
                    calloutEl.classList.remove('d-flex');
                }
            }

            // Stock check on Add button
            const btn = document.getElementById('btnModalAddCombo');
            if (btn) {
                if (avail1 <= 0 || avail2 <= 0) {
                    btn.disabled = true;
                    if (warningEl) {
                        warningEl.textContent = avail1 <= 0 ? `${currentComboItem1.name} is currently out of stock.` : `${currentComboItem2.name} is currently out of stock.`;
                        warningEl.classList.remove('d-none');
                    }
                } else {
                    btn.disabled = false;
                }
            }

            if (comboModalInstance) {
                comboModalInstance.show();
            }
        };

        window.openComboModal = openComboModal;

        // Fetch data
        const loadMenuData = async () => {
            const vendorsList = await CustomerApi.getVendors();
            let newData = [];
            let newAllItems = [];
            for (let v of vendorsList) {
                const menu = await CustomerApi.getMenu(v.id);
                newData.push({ ...v, menu: menu });
                newAllItems = newAllItems.concat(menu);
            }
            fullData = newData;
            allFoodItems = newAllItems;

            if (currentSelectedItem) {
                const freshItem = allFoodItems.find(i => Number(i.id) === Number(currentSelectedItem.id));
                if (freshItem) {
                    currentSelectedItem.stock = freshItem.stock;
                    currentSelectedItem.isAvailable = freshItem.isAvailable;
                }
            }

            const searchVal = searchInput ? searchInput.value : '';
            renderUnifiedMenu(fullData, searchVal);
        };

        let fullData = [];

        // Initial setup
        const searchInput = document.getElementById("globalSearchInput");
        if (searchInput) {
            searchInput.addEventListener("input", (e) => {
                renderUnifiedMenu(fullData, e.target.value);
            });
        }

        await loadMenuData();
        setInterval(loadMenuData, 2000);

        // Recommendations function exposed globally for home.html auth events and cart updates
        window.renderRecommendations = async function() {
            const recSection = document.getElementById("recommendationSection");
            const recList = document.getElementById("recommendationList");
            if (!recSection || !recList) return;

            try {
                const cartItems = CustomerApi.getCart();
                const recs = await CustomerApi.getRecommendations(cartItems, 0) || [];
                if (recs && recs.length > 0) {
                    recSection.style.display = 'block';
                    let recHtml = '';
                    recs.forEach(rec => {
                        // Make sure items are cached in allFoodItems so modals work
                        if (!allFoodItems.find(i => Number(i.id) === Number(rec.id))) {
                            allFoodItems.push(rec);
                        }
                        if (rec.pairedItem && !allFoodItems.find(i => Number(i.id) === Number(rec.pairedItem.id))) {
                            allFoodItems.push(rec.pairedItem);
                        }

                        let badgeClass = 'bg-primary-subtle text-primary';
                        let badgeText = 'Frequently Ordered Together';
                        if (rec.recommendationType === 'personalized') {
                            badgeClass = 'bg-warning-subtle text-dark border border-warning';
                            badgeText = '<i class="bi bi-star-fill text-warning me-1"></i> Recommended for You';
                        } else if (rec.recommendationType === 'cart_pairing') {
                            badgeClass = 'bg-info-subtle text-info-emphasis';
                            badgeText = '<i class="bi bi-cart-plus me-1"></i> Pairs With Your Cart';
                        } else {
                            badgeClass = 'bg-success-subtle text-success';
                            badgeText = '<i class="bi bi-fire me-1"></i> Popular Combo';
                        }

                        const safeRecName = escapeHtml(rec.name);
                        const safeRecPrice = Number(rec.price || 0).toFixed(2);
                        const safeRecId = Number(rec.id);

                        if (rec.pairedItem) {
                            const safePairedName = escapeHtml(rec.pairedItem.name);
                            const safePairedPrice = Number(rec.pairedItem.price || 0).toFixed(2);
                            const safePairedId = Number(rec.pairedItem.id);
                            const safeComboPrice = Number(rec.comboPrice || 0).toFixed(2);
                            recHtml += `
                                <div class="col-12 col-md-4">
                                    <div class="card h-100 border shadow-sm rounded-3">
                                        <div class="card-body p-3 d-flex flex-column justify-content-between">
                                            <div>
                                                <div class="mb-2">
                                                    <span class="badge ${badgeClass} small">${badgeText}</span>
                                                </div>
                                                <div class="fw-bold text-dark fs-6 mb-1">
                                                    ${safePairedName} + ${safeRecName}
                                                </div>
                                                <div class="text-muted small mb-2">
                                                    <span class="text-dark fw-bold">RM ${safePairedPrice}</span>
                                                    <span class="mx-1">+</span>
                                                    <span class="text-dark fw-bold">RM ${safeRecPrice}</span>
                                                </div>
                                            </div>
                                            <div class="d-flex gap-2 mt-2 pt-2 border-top">
                                                <button class="btn btn-sm btn-outline-secondary flex-grow-1" onclick="window.openItemModal(${safeRecId})">
                                                    + Item (RM ${safeRecPrice})
                                                </button>
                                                <button class="btn btn-sm btn-app btn-app-primary fw-bold flex-grow-1 text-white" onclick="window.openComboModal(${safePairedId}, ${safeRecId})">
                                                    <i class="bi bi-plus-circle me-1"></i> Add Combo (RM ${safeComboPrice})
                                                </button>
                                            </div>
                                        </div>
                                    </div>
                                </div>
                            `;
                        } else {
                            recHtml += `
                                <div class="col-12 col-md-4">
                                    <div class="card h-100 border shadow-sm rounded-3">
                                        <div class="card-body p-3 d-flex flex-column justify-content-between">
                                            <div>
                                                <div class="mb-2">
                                                    <span class="badge ${badgeClass} small">${badgeText}</span>
                                                </div>
                                                <div class="fw-bold text-dark fs-6 mb-1">${safeRecName}</div>
                                                <div class="text-accent fw-bold small mb-2">RM ${safeRecPrice}</div>
                                            </div>
                                            <div class="mt-2 pt-2 border-top">
                                                <button class="btn btn-sm btn-app btn-app-primary fw-bold w-100 text-white" onclick="window.openItemModal(${safeRecId})">
                                                    <i class="bi bi-plus-circle me-1"></i> Add to Cart
                                                </button>
                                            </div>
                                        </div>
                                    </div>
                                </div>
                            `;
                        }
                    });
                    recList.innerHTML = recHtml;
                } else {
                    recSection.style.display = 'none';
                    recList.innerHTML = '';
                }
            } catch (err) {
                console.error("Failed to render recommendations:", err);
                recSection.style.display = 'none';
                recList.innerHTML = '';
            }
        };

        // Drink Cross-Selling Feature
        let currentDrinkRecommendation = null;

        const dismissDrinkToast = () => {
            const toastEl = document.getElementById('drinkCrossSellToast');
            if (toastEl) {
                toastEl.style.display = 'none';
            }
            const remarkInput = document.getElementById('drinkCrossSellRemark');
            if (remarkInput) {
                remarkInput.value = '';
            }
        };

        const showDrinkRecommendation = async (foodItemId) => {
            const toastEl = document.getElementById('drinkCrossSellToast');
            if (!toastEl) return;

            try {
                const cart = CustomerApi.getCart();
                const cartDrinkIds = cart.filter(i => i.category === 'Beverage').map(i => i.id);
                // Only exclude drinks that are already in the active cart
                const excludedIds = Array.from(new Set(cartDrinkIds));

                const drink = await CustomerApi.getDrinkRecommendation(foodItemId, excludedIds);
                if (!drink) {
                    toastEl.style.display = 'none';
                    return;
                }

                currentDrinkRecommendation = drink;

                if (!allFoodItems.find(i => Number(i.id) === Number(drink.id))) {
                    allFoodItems.push(drink);
                }

                const titleEl = document.getElementById('drinkCrossSellTitle');
                if (titleEl) {
                    titleEl.textContent = drink.promptMessage || `Would you like to add ${drink.name}?`;
                }

                const priceEl = document.getElementById('drinkCrossSellPrice');
                if (priceEl) {
                    priceEl.textContent = `RM ${drink.price.toFixed(2)}`;
                }

                const badgeEl = document.getElementById('drinkCrossSellBadge');
                if (badgeEl) {
                    if (drink.source === 'member_history') {
                        badgeEl.innerHTML = '<i class="bi bi-star-fill text-warning me-1"></i> Based on your past orders';
                    } else if (drink.source === 'shared_history' || drink.source === 'apriori_rule') {
                        badgeEl.innerHTML = '<i class="bi bi-cup-straw text-warning me-1"></i> Frequently Ordered Together';
                    } else {
                        badgeEl.innerHTML = '<i class="bi bi-fire text-danger me-1"></i> Popular Drink Choice';
                    }
                }

                const stockEl = document.getElementById('drinkCrossSellStock');
                if (stockEl) {
                    const inCart = cart.filter(i => String(i.id) === String(drink.id)).reduce((s, i) => s + (Number(i.qty) || 0), 0);
                    const avail = Math.max(0, (drink.stock || 0) - inCart);
                    stockEl.textContent = `${avail} in stock`;
                }

                const imgEl = document.getElementById('drinkCrossSellImage');
                const iconEl = document.getElementById('drinkCrossSellIcon');
                if (drink.img && imgEl && iconEl) {
                    imgEl.src = drink.img;
                    imgEl.classList.remove('d-none');
                    iconEl.classList.add('d-none');
                } else if (imgEl && iconEl) {
                    imgEl.classList.add('d-none');
                    iconEl.classList.remove('d-none');
                }

                // Render dynamic quick modifier pills (Optional: unselected by default)
                const modContainer = document.getElementById('drinkCrossSellModifiers');
                if (modContainer) {
                    modContainer.innerHTML = '';
                    if (drink.modifiers && drink.modifiers.length > 0) {
                        drink.modifiers.forEach((sec, sIdx) => {
                            let pillsHtml = '';
                            (sec.options || []).forEach((opt, oIdx) => {
                                const optVal = escapeAttr(opt.name);
                                const secVal = escapeAttr(sec.name);
                                const optText = escapeHtml(opt.name);
                                const safeSecId = escapeAttr(sec.id || sIdx);
                                const safeOptId = escapeAttr(opt.id || oIdx);
                                pillsHtml += `
                                    <input type="radio" class="btn-check quick-drink-mod-radio"
                                           name="quick_drink_sec_${safeSecId}" id="qdrink_${safeSecId}_${safeOptId}"
                                           value="${optVal}" data-section="${secVal}">
                                    <label class="btn btn-outline-secondary btn-sm py-0 px-2" for="qdrink_${safeSecId}_${safeOptId}" style="font-size: 0.75rem;">${optText}</label>
                                `;
                            });
                            modContainer.innerHTML += `
                                <div class="d-flex align-items-center justify-content-between">
                                    <span class="text-muted fw-bold me-2" style="font-size: 0.75rem;">${escapeHtml(sec.name)}:</span>
                                    <div class="btn-group btn-group-sm" role="group">
                                        ${pillsHtml}
                                    </div>
                                </div>
                            `;
                        });

                        // Allow deselecting a modifier option if clicked again
                        modContainer.querySelectorAll('.quick-drink-mod-radio').forEach(radio => {
                            radio.dataset.wasChecked = radio.checked ? 'true' : 'false';
                            radio.addEventListener('click', function() {
                                if (this.dataset.wasChecked === 'true') {
                                    this.checked = false;
                                    this.dataset.wasChecked = 'false';
                                } else {
                                    modContainer.querySelectorAll(`input[name="${this.name}"]`).forEach(r => r.dataset.wasChecked = 'false');
                                    this.dataset.wasChecked = 'true';
                                }
                            });
                        });

                        modContainer.classList.remove('d-none');
                    } else {
                        modContainer.classList.add('d-none');
                    }
                }

                // Clear optional remark input on new recommendation
                const remarkInput = document.getElementById('drinkCrossSellRemark');
                if (remarkInput) {
                    remarkInput.value = '';
                }

                const btnAdd = document.getElementById('btnAddDrinkQuick');
                if (btnAdd) {
                    btnAdd.disabled = false;
                    btnAdd.innerHTML = `<i class="bi bi-plus-circle me-1"></i> Add Drink`;
                }

                toastEl.style.display = 'block';

            } catch (err) {
                console.error("Failed to fetch drink recommendation:", err);
                toastEl.style.display = 'none';
            }
        };

        const btnDismiss = document.getElementById('btnDismissDrink');
        if (btnDismiss) btnDismiss.addEventListener('click', dismissDrinkToast);

        const btnDismissText = document.getElementById('btnDismissDrinkText');
        if (btnDismissText) btnDismissText.addEventListener('click', dismissDrinkToast);

        const btnAddQuick = document.getElementById('btnAddDrinkQuick');
        if (btnAddQuick) {
            btnAddQuick.addEventListener('click', () => {
                if (!currentDrinkRecommendation) return;

                const drink = currentDrinkRecommendation;
                const cart = CustomerApi.getCart();
                const inCart = cart.filter(i => String(i.id) === String(drink.id)).reduce((s, i) => s + (Number(i.qty) || 0), 0);
                if (typeof drink.stock === 'number' && inCart + 1 > drink.stock) {
                    alert(`Sorry, ${drink.name} is out of stock.`);
                    dismissDrinkToast();
                    return;
                }

                let selectedMods = [];
                document.querySelectorAll('.quick-drink-mod-radio:checked').forEach(r => {
                    selectedMods.push(`${r.getAttribute('data-section')}: ${r.value}`);
                });
                const custStr = selectedMods.join(', ');

                const remarkInput = document.getElementById('drinkCrossSellRemark');
                const textNotes = (remarkInput?.value || '').trim();

                let cartItem = { ...drink };
                let suffix = [];
                if (custStr) suffix.push(custStr);
                if (textNotes) suffix.push(textNotes);
                if (suffix.length > 0) {
                    cartItem.name = `${cartItem.name} (${suffix.join(' | ')})`;
                }
                cartItem.customizations = custStr;
                cartItem.notes = textNotes;

                btnAddQuick.disabled = true;
                btnAddQuick.innerHTML = '<i class="bi bi-check2"></i> Added!';

                CustomerApi.addToCart(cartItem);
                updateCartBadge();

                if (window.renderRecommendations) {
                    window.renderRecommendations();
                }



                if (remarkInput) {
                    remarkInput.value = '';
                }

                setTimeout(() => {
                    const toastEl = document.getElementById('drinkCrossSellToast');
                    if (toastEl) toastEl.style.display = 'none';
                    btnAddQuick.disabled = false;
                    btnAddQuick.innerHTML = '<i class="bi bi-plus-circle me-1"></i> Add Drink';
                }, 600);
            });
        }

        window.showDrinkRecommendation = showDrinkRecommendation;
        window.dismissDrinkToast = dismissDrinkToast;

        await window.renderRecommendations();
    }

    // ---------------------------------------------------------
    // PAGE: CART
    // ---------------------------------------------------------
    const cartContainer = document.getElementById("cartContainer");
    if (cartContainer) {
        let currentUser = null;
        try { CustomerApi.getMe().then(u => currentUser = u); } catch(e) {}

        const renderCart = async () => {
            if (!currentUser) {
                try { currentUser = await CustomerApi.getMe(); } catch(e) {}
            }
            const cart = CustomerApi.getCart();
            cartContainer.innerHTML = '';

            if (cart.length === 0) {
                cartContainer.innerHTML = '<div class="text-center p-5 text-muted"><i class="bi bi-cart-x fs-1"></i><p class="mt-2">Your cart is empty</p></div>';
                document.getElementById("cartSummary").style.display = 'none';
                return;
            }

            cart.forEach(item => {
                let extraHtml = "";
                if (item.customizations) {
                    extraHtml += `<div class="small text-muted fst-italic">Customizations: ${escapeHtml(item.customizations)}</div>`;
                }
                if (item.notes) {
                    extraHtml += `<div class="small text-muted fst-italic">Notes: ${escapeHtml(item.notes)}</div>`;
                }

                if (typeof item.stock === 'number') {
                    const combinedQty = cart.filter(i => Number(i.id) === Number(item.id)).reduce((sum, i) => sum + i.qty, 0);
                    const remainingStock = item.stock - combinedQty;
                    if (remainingStock > 0) {
                        extraHtml += `<div class="small text-muted mt-1">${remainingStock} available</div>`;
                    }
                    // If remainingStock <= 0, do nothing. Display the item normally in cart.
                }

                const rawDataId = item.cartItemId ? item.cartItemId : String(item.id);
                const safeDataId = escapeAttr(rawDataId);
                const safeItemName = escapeHtml(item.name);
                const safePrice = Number(item.price || 0).toFixed(2);
                const safeQty = Number(item.qty || 1);

                cartContainer.innerHTML += `
                    <div class="cart-item flex-column align-items-stretch">
                        <div class="d-flex justify-content-between align-items-start mb-2">
                            <div>
                                <div class="fw-bold text-dark">${safeItemName}</div>
                                <div class="text-accent fw-bold">RM ${safePrice}</div>
                                ${extraHtml}
                            </div>
                            <div class="qty-controls shrink-0">
                                <button class="qty-btn btn-minus" data-id="${safeDataId}">-</button>
                                <span class="fw-bold px-2">${safeQty}</span>
                                <button class="qty-btn btn-plus" data-id="${safeDataId}">+</button>
                            </div>
                        </div>
                    </div>
                `;
            });

            // Pre-payment live stock validation
            let hasStockViolation = false;
            let stockViolationMessages = [];
            const cartStockAlert = document.getElementById("cartStockAlert");
            const btnProceedCheckout = document.getElementById("btnProceedCheckout");

            try {
                const liveMenuItems = await CustomerApi.checkStock(cart.map(i => Number(i.id)));
                const itemTotals = {};
                cart.forEach(i => {
                    const id = Number(i.id);
                    itemTotals[id] = (itemTotals[id] || 0) + Number(i.qty || 1);
                });

                if (Array.isArray(liveMenuItems) && liveMenuItems.length > 0) {
                    for (const [idStr, requestedQty] of Object.entries(itemTotals)) {
                        const itemId = Number(idStr);
                        const liveItem = liveMenuItems.find(m => Number(m.id || m.menuItemId) === itemId);
                        if (!liveItem || liveItem.isAvailable === false || (typeof liveItem.stock === 'number' && liveItem.stock <= 0)) {
                            hasStockViolation = true;
                            const name = liveItem ? liveItem.name : "An item in your cart";
                            stockViolationMessages.push(`"${name}" is currently sold out.`);
                        } else if (typeof liveItem.stock === 'number' && requestedQty > liveItem.stock) {
                            hasStockViolation = true;
                            stockViolationMessages.push(`"${liveItem.name}" exceeds stock. Only ${liveItem.stock} available (you requested ${requestedQty}).`);
                        }
                    }
                }
            } catch (err) {
                console.warn("Could not check live stock", err);
            }

            if (cartStockAlert) {
                if (hasStockViolation) {
                    cartStockAlert.innerHTML = `<strong><i class="bi bi-exclamation-triangle-fill me-1"></i> Stock Unavailable:</strong><ul class="mb-0 ps-3 mt-1">${stockViolationMessages.map(m => `<li>${escapeHtml(m)}</li>`).join('')}</ul>`;
                    cartStockAlert.classList.remove('d-none');
                } else {
                    cartStockAlert.classList.add('d-none');
                    cartStockAlert.innerHTML = '';
                }
            }

            if (btnProceedCheckout) {
                if (hasStockViolation) {
                    btnProceedCheckout.classList.add('disabled');
                    btnProceedCheckout.style.pointerEvents = 'none';
                    btnProceedCheckout.style.opacity = '0.5';
                } else {
                    btnProceedCheckout.classList.remove('disabled');
                    btnProceedCheckout.style.pointerEvents = 'auto';
                    btnProceedCheckout.style.opacity = '1';
                }
            }

            document.getElementById("cartSummary").style.display = 'block';

            const subtotal = CustomerApi.getCartTotal();
            const elSubtotalRow = document.getElementById("cartSubtotalRow");
            const elSubtotal = document.getElementById("cartSubtotal");
            const elDiscountRow = document.getElementById("cartDiscountRow");
            const elDiscount = document.getElementById("cartDiscount");
            const elTotal = document.getElementById("cartTotal");

            if (currentUser && currentUser.role === 'Customer') {
                const discount = subtotal * 0.10;
                const finalTotal = subtotal - discount;

                if(elSubtotalRow) { elSubtotalRow.classList.remove('d-none'); elSubtotalRow.style.setProperty('display', 'flex', 'important'); }
                if(elSubtotal) elSubtotal.textContent = "RM " + subtotal.toFixed(2);
                if(elDiscountRow) { elDiscountRow.classList.remove('d-none'); elDiscountRow.style.setProperty('display', 'flex', 'important'); }
                if(elDiscount) elDiscount.textContent = "-RM " + discount.toFixed(2);

                if(elTotal) elTotal.textContent = "RM " + finalTotal.toFixed(2);
            } else {
                if(elSubtotalRow) { elSubtotalRow.classList.add('d-none'); elSubtotalRow.style.display = 'none'; }
                if(elDiscountRow) { elDiscountRow.classList.add('d-none'); elDiscountRow.style.display = 'none'; }
                if(elTotal) elTotal.textContent = "RM " + subtotal.toFixed(2);
            }
        };

        renderCart();

        cartContainer.addEventListener('click', (e) => {
            if (e.target.classList.contains('btn-minus')) {
                let idAttr = e.target.getAttribute('data-id');
                CustomerApi.updateCartQty(idAttr, -1);
                renderCart(); updateCartBadge();
            }
            if (e.target.classList.contains('btn-plus')) {
                let idAttr = e.target.getAttribute('data-id');
                let success = CustomerApi.updateCartQty(idAttr, 1);
                if (success === false) {
                    let container = document.getElementById('toast-container');
                    if (!container) {
                        container = document.createElement('div');
                        container.id = 'toast-container';
                        container.className = 'position-fixed bottom-0 end-0 p-3';
                        container.style.zIndex = '1100';
                        document.body.appendChild(container);
                    }
                    const toastHtml = `
                        <div class="toast align-items-center text-bg-danger border-0 show" role="alert">
                            <div class="d-flex">
                                <div class="toast-body fw-bold">No more stock available.</div>
                                <button type="button" class="btn-close btn-close-white me-2 m-auto" onclick="this.parentElement.parentElement.remove()"></button>
                            </div>
                        </div>
                    `;
                    const temp = document.createElement('div');
                    temp.innerHTML = toastHtml;
                    const toastEl = temp.firstElementChild;
                    container.appendChild(toastEl);
                    setTimeout(() => { if (toastEl.parentElement) toastEl.remove(); }, 3000);
                }
                renderCart(); updateCartBadge();
            }
        });
    }

    // ---------------------------------------------------------
    // PAGE: CHECKOUT
    // ---------------------------------------------------------
    const checkoutForm = document.getElementById("checkoutForm");
    if (checkoutForm) {
        const tableNoInput = document.getElementById("tableNo");
        const tableNumberBlock = document.getElementById("tableNumberBlock");
        const takeawayInfoBlock = document.getElementById("takeawayInfoBlock");
        const tableFeedback = document.getElementById("tableStatusFeedback");
        const radioDineIn = document.getElementById("orderTypeDineIn");
        const radioTakeaway = document.getElementById("orderTypeTakeaway");
        const btnPlaceOrder = document.getElementById("btnPlaceOrder");

        let currentValidatedTable = null;

        const updateTableValidation = async () => {
            const isTakeaway = radioTakeaway && radioTakeaway.checked;
            if (isTakeaway) {
                if (tableNumberBlock) tableNumberBlock.classList.add('d-none');
                if (takeawayInfoBlock) takeawayInfoBlock.classList.remove('d-none');
                if (tableNoInput) {
                    tableNoInput.value = 'Takeaway';
                }
                if (tableFeedback) tableFeedback.innerHTML = '';
                if (btnPlaceOrder) btnPlaceOrder.disabled = false;
                return;
            }

            // Dine-in mode
            if (tableNumberBlock) tableNumberBlock.classList.remove('d-none');
            if (takeawayInfoBlock) takeawayInfoBlock.classList.add('d-none');

            const scannedTable = localStorage.getItem("scanned_table");
            if (!scannedTable || !scannedTable.trim()) {
                if (tableNoInput) tableNoInput.value = '';
                if (tableFeedback) {
                    tableFeedback.innerHTML = '<span class="text-danger fw-bold"><i class="bi bi-exclamation-triangle-fill me-1"></i>No table QR code detected. Please scan a table QR code or select <strong>Takeaway</strong> above.</span>';
                }
                currentValidatedTable = null;
                if (btnPlaceOrder) btnPlaceOrder.disabled = true;
                return;
            }

            if (tableFeedback) {
                tableFeedback.innerHTML = '<span class="text-muted"><span class="spinner-border spinner-border-sm me-1"></span>Verifying table...</span>';
            }

            const valResult = await CustomerApi.validateTable(scannedTable);
            if (valResult.valid && valResult.isActive) {
                currentValidatedTable = valResult.tableNumber;
                if (tableNoInput) tableNoInput.value = valResult.tableNumber;
                if (tableFeedback) {
                    tableFeedback.innerHTML = `<span class="text-success fw-bold"><i class="bi bi-check-circle-fill me-1"></i>${escapeHtml(valResult.tableNumber)} verified from QR scan</span>`;
                }
                if (btnPlaceOrder) btnPlaceOrder.disabled = false;
            } else {
                currentValidatedTable = null;
                if (tableNoInput) tableNoInput.value = scannedTable;
                if (tableFeedback) {
                    const msg = valResult.message || "Invalid or inactive table.";
                    tableFeedback.innerHTML = `<span class="text-danger fw-bold"><i class="bi bi-x-circle-fill me-1"></i>${escapeHtml(msg)} Please select <strong>Takeaway</strong> or scan an active table QR.</span>`;
                }
                if (btnPlaceOrder) btnPlaceOrder.disabled = true;
            }
        };

        if (radioDineIn) radioDineIn.addEventListener('change', updateTableValidation);
        if (radioTakeaway) radioTakeaway.addEventListener('change', updateTableValidation);

        await updateTableValidation();

        let currentUser = null;
        try { currentUser = await CustomerApi.getMe(); } catch(e) {}

        const subtotal = CustomerApi.getCartTotal();
        const elSubtotalRow = document.getElementById("checkoutSubtotalRow");
        const elSubtotal = document.getElementById("checkoutSubtotal");
        const elDiscountRow = document.getElementById("checkoutDiscountRow");
        const elDiscount = document.getElementById("checkoutDiscount");
        const elTotal = document.getElementById("checkoutTotal");

        if (currentUser && currentUser.role === 'Customer') {
            const discount = subtotal * 0.10;
            const finalTotal = subtotal - discount;

            if(elSubtotalRow) { elSubtotalRow.classList.remove('d-none'); elSubtotalRow.style.setProperty('display', 'flex', 'important'); }
            if(elSubtotal) elSubtotal.textContent = "RM " + subtotal.toFixed(2);
            if(elDiscountRow) { elDiscountRow.classList.remove('d-none'); elDiscountRow.style.setProperty('display', 'flex', 'important'); }
            if(elDiscount) elDiscount.textContent = "-RM " + discount.toFixed(2);

            if(elTotal) elTotal.textContent = "RM " + finalTotal.toFixed(2);
        } else {
            if(elTotal) elTotal.textContent = "RM " + subtotal.toFixed(2);
        }

        checkoutForm.addEventListener("submit", async (e) => {
            e.preventDefault();

            const cartItems = CustomerApi.getCart();
            if (!cartItems || cartItems.length === 0) {
                alert("Your cart is empty! Please add items before checking out.");
                window.location.href = "/customer/home.html";
                return;
            }

            const isTakeaway = radioTakeaway && radioTakeaway.checked;
            let orderTableNo = "";
            let orderType = "dine_in";

            if (isTakeaway) {
                orderTableNo = "Takeaway";
                orderType = "takeaway";
            } else {
                if (!currentValidatedTable) {
                    alert("Please scan a valid active table QR code or select Takeaway.");
                    return;
                }
                orderTableNo = currentValidatedTable;
                orderType = "dine_in";
            }

            const btn = document.getElementById("btnPlaceOrder");
            const errBox = document.getElementById("checkoutError");
            btn.disabled = true;
            btn.textContent = "Processing...";
            if (errBox) errBox.classList.add("d-none");

            const method = document.getElementById("paymentMethod").value;

            try {
                const result = await CustomerApi.placeOrder(orderTableNo, method, orderType);
                if (result.paymentUrl) {
                    window.location.href = result.paymentUrl;
                } else {
                    window.location.href = "/customer/confirmation.html";
                }
            } catch (err) {
                btn.disabled = false;
                btn.textContent = "Place Order";
                if (errBox) {
                    errBox.textContent = err.message || "Failed to place order. Please try again.";
                    errBox.classList.remove("d-none");
                }
            }
        });
    }

    // ---------------------------------------------------------
    // PAGE: CONFIRMATION / TRACKING
    // ---------------------------------------------------------
    const trackingInfo = document.getElementById("trackingInfo");
    if (trackingInfo) {
        let lastTrackerJson = "";
        let trackingCurrentUser = null;
        try { trackingCurrentUser = await CustomerApi.getMe(); } catch(e) {}

        const updateTracker = async () => {

            if (!trackingCurrentUser) {
                try { trackingCurrentUser = await CustomerApi.getMe(); } catch(e) {}
            }
            const activeOrderIds = CustomerApi.getActiveOrders();
            if (!activeOrderIds || activeOrderIds.length === 0) {
                trackingInfo.innerHTML = '<div class="text-center py-5 text-muted"><i class="bi bi-receipt fs-1 mb-3 d-block"></i><h4>No active orders</h4><p>Place an order to start tracking.</p></div>';
                lastTrackerJson = "";
                return;
            }

            const orders = [];
            for (let id of activeOrderIds) {
                try {
                    const token = CustomerApi.getOrderToken ? CustomerApi.getOrderToken(id) : null;
                    const url = token ? `/api/order/${id}?token=${encodeURIComponent(token)}` : `/api/order/${id}`;
                    const res = await fetch(url);
                    if (res.ok) {
                        orders.push(await res.json());
                    }
                } catch(e) {}
            }

            if (orders.length === 0) {
                trackingInfo.innerHTML = '<div class="text-center py-5 text-muted"><i class="bi bi-receipt fs-1 mb-3 d-block"></i><h4>No active orders found</h4></div>';
                lastTrackerJson = "";
                return;
            }

            // Sort orders descending by createdAt
            orders.sort((a, b) => new Date(b.createdAt) - new Date(a.createdAt));

            const currentJson = JSON.stringify(orders);
            if (currentJson === lastTrackerJson) return; // Prevent flicker
            lastTrackerJson = currentJson;

            trackingInfo.innerHTML = ''; // Clear once before rendering all

            orders.forEach(order => {
                let computedStatus = "Pending";
                if (order.vendorOrders && order.vendorOrders.length > 0) {
                    if (order.vendorOrders.some(vo => vo.status === "Pending")) {
                        computedStatus = "Pending";
                    } else if (order.vendorOrders.some(vo => vo.status === "Preparing")) {
                        computedStatus = "Preparing";
                    } else if (order.vendorOrders.some(vo => vo.status === "Ready")) {
                        computedStatus = "Ready";
                    } else if (order.vendorOrders.every(vo => vo.status === "Completed")) {
                        computedStatus = "Completed";
                    }
                }

                let pct = 10;
                let msg = "Order placed, waiting for vendor.";
                let overallColor = "bg-primary";

                if (order.vendorOrders && order.vendorOrders.length > 1) {
                    const hasPending = order.vendorOrders.some(vo => vo.status === "Pending");
                    const hasReadyOrCompleted = order.vendorOrders.some(vo => vo.status === "Ready" || vo.status === "Completed");
                    if (hasPending && hasReadyOrCompleted) {
                        msg = "Waiting for remaining vendors.";
                    }
                }

                if (computedStatus === "Preparing") {
                    pct = 50;
                    msg = "Vendor is preparing your food.";
                    overallColor = "bg-warning text-dark";
                } else if (computedStatus === "Ready") {
                    pct = 100;
                    msg = "Food is ready for pickup!";
                    overallColor = "bg-success";
                } else if (computedStatus === "Completed") {
                    pct = 100;
                    msg = "Completed / Handed Over";
                    overallColor = "bg-secondary";
                }

                let dateStr = new Date(order.createdAt).toLocaleString();

                let vendorsHtml = (order.vendorOrders || []).map(vo => {
                    let itemsHtml = (vo.items || []).map(item => {
                        let extraHtml = '';
                        if (item.customizations) {
                            extraHtml += `<div class="text-muted fst-italic" style="font-size: 0.75rem;">Customizations: ${escapeHtml(item.customizations)}</div>`;
                        }
                        if (item.notes) {
                            extraHtml += `<div class="text-muted fst-italic" style="font-size: 0.75rem;">Notes: ${escapeHtml(item.notes)}</div>`;
                        }
                        const itemQty = Number(item.qty || 1);
                        const itemSubtotal = Number(item.subtotal || 0).toFixed(2);
                        const itemPrice = Number(item.price || 0).toFixed(2);
                        return `
                        <div class="mb-2">
                            <div class="d-flex justify-content-between small">
                                <span>${itemQty}x ${escapeHtml(item.name)}</span>
                                <span>RM ${itemSubtotal}</span>
                            </div>
                            <div class="text-muted" style="font-size: 0.75rem;">(RM ${itemPrice} each)</div>
                            ${extraHtml}
                        </div>
                    `}).join('');

                    let vStatusBadge = 'bg-primary';
                    let vPct = 10;
                    let vColor = 'bg-primary';

                    if (vo.status === 'Preparing') {
                        vStatusBadge = 'bg-warning text-dark';
                        vPct = 50;
                        vColor = 'bg-warning';
                    }
                    if (vo.status === 'Ready') {
                        vStatusBadge = 'bg-success';
                        vPct = 100;
                        vColor = 'bg-success';
                    }
                    if (vo.status === 'Completed') {
                        vStatusBadge = 'bg-secondary';
                        vPct = 100;
                        vColor = 'bg-secondary';
                    }

                    return `
                        <div class="border rounded p-3 mb-3 bg-light">
                            <div class="d-flex justify-content-between align-items-center mb-2">
                                <h6 class="mb-0 fw-bold">${escapeHtml(vo.vendorName)}</h6>
                                <span class="badge ${vStatusBadge}">${escapeHtml(vo.status)}</span>
                            </div>
                            <div class="progress mb-3" style="height: 5px;">
                                <div class="progress-bar ${vColor} ${vPct<100?'progress-bar-animated progress-bar-striped':''}" role="progressbar" style="width: ${vPct}%"></div>
                            </div>
                            ${itemsHtml}
                        </div>
                    `;
                }).join('');

                let totalHtml = '';
                if (trackingCurrentUser && trackingCurrentUser.role === 'Customer') {
                    let rawSubtotal = 0;
                    if (order.vendorOrders) {
                        order.vendorOrders.forEach(vo => {
                            if (vo.items) vo.items.forEach(item => {
                                rawSubtotal += (Number(item.price || 0) * Number(item.qty || 1));
                            });
                        });
                    }
                    const discount = rawSubtotal - Number(order.total || 0);
                    totalHtml = `
                        <div class="d-flex justify-content-between align-items-center mt-4 pt-3 border-top">
                            <span class="text-muted">Subtotal</span>
                            <span class="fw-bold">RM ${rawSubtotal.toFixed(2)}</span>
                        </div>
                        <div class="d-flex justify-content-between align-items-center mt-2 text-success">
                            <span>Member Discount (10%)</span>
                            <span>-RM ${discount.toFixed(2)}</span>
                        </div>
                        <div class="d-flex justify-content-between align-items-center mt-2 pt-2 border-top">
                            <span class="fw-bold">Total Amount</span>
                            <span class="fs-4 fw-bold text-accent">RM ${Number(order.total || 0).toFixed(2)}</span>
                        </div>
                    `;
                } else {
                    totalHtml = `
                        <div class="d-flex justify-content-between align-items-center mt-4 pt-3 border-top">
                            <span class="fw-bold">Total Amount</span>
                            <span class="fs-4 fw-bold text-accent">RM ${Number(order.total || 0).toFixed(2)}</span>
                        </div>
                    `;
                }

                const orderCard = document.createElement('div');
                orderCard.className = 'order-tracker-card mb-5 border-bottom pb-4';
                const safeOrderId = escapeHtml(order.id);
                const safeAttrOrderId = escapeAttr(order.id);
                const isTakeawayOrder = order.table && order.table.toLowerCase() === 'takeaway';
                const safeTableNumber = escapeHtml(order.table);
                const tableDisplayHtml = isTakeawayOrder ? '<span class="badge bg-info-subtle text-info-emphasis px-3 py-1 fs-6"><i class="bi bi-bag-check me-1"></i>Takeaway</span>' : `Table ${safeTableNumber}`;

                orderCard.innerHTML = `
                    <div class="text-center mb-4">
                        <h1 class="display-4 fw-bold text-dark">#${safeOrderId}</h1>
                        <p class="text-muted mb-1">${tableDisplayHtml}</p>
                        <p class="text-muted small">${escapeHtml(dateStr)}</p>
                        <h4 class="mt-3 text-accent">${escapeHtml(msg)}</h4>
                    </div>

                    <div class="progress mb-4" style="height: 8px;">
                        <div class="progress-bar ${overallColor} ${pct<100?'progress-bar-animated progress-bar-striped':''}" role="progressbar" style="width: ${pct}%"></div>
                    </div>

                    <div class="card border-0 shadow-sm mb-4">
                        <div class="card-body p-4">
                            <h5 class="fw-bold mb-4 border-bottom pb-2">Order Status by Vendor</h5>
                            ${vendorsHtml}

                            ${totalHtml}
                        </div>
                    </div>

                    ${(computedStatus === "Completed" || computedStatus === "Done" || (order.status && (order.status === "Completed" || order.status === "Done"))) ? `
                    <div class="text-center mt-4">
                        <button class="btn btn-outline-secondary w-100 py-3 rounded-3 btnDismissOrder" data-id="${safeAttrOrderId}">
                            Dismiss Order #${safeOrderId}
                        </button>
                    </div>` : ''}
                `;
                trackingInfo.appendChild(orderCard);
            });

            document.querySelectorAll('.btnDismissOrder').forEach(btn => {
                btn.addEventListener('click', (e) => {
                    const btnEl = e.currentTarget || e.target.closest('.btnDismissOrder');
                    const idToRemove = parseInt(btnEl.getAttribute('data-id'));
                    if (!idToRemove) return;
                    let active = CustomerApi.getActiveOrders();
                    active = active.filter(id => id !== idToRemove);
                    localStorage.setItem("mock_customer_order_ids", JSON.stringify(active));

                    if(localStorage.getItem("mock_active_order_id") == idToRemove) {
                        localStorage.removeItem("mock_active_order_id");
                    }

                    lastTrackerJson = ""; // Force refresh
                    updateTracker();
                });
            });
        };

        updateTracker();

        // Poll for updates (real backend polling)
        if(document.getElementById("liveTrackingActive")) {
            setInterval(updateTracker, 2000);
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
