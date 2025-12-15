let selectedDates = new Set();
const calendarDays = document.querySelectorAll(".calendar-day");
let isDragging = false;
let selectedSaleId = null;

// Drag selection for calendar
calendarDays.forEach(day => {
    day.addEventListener("mousedown", () => {
        isDragging = true;
        toggleDateSelection(day);
    });
    day.addEventListener("mouseenter", () => {
        if (isDragging) toggleDateSelection(day);
    });
});
window.addEventListener("mouseup", () => isDragging = false);

// Reset selection on store change
document.getElementById("storeId").addEventListener("change", () => {
    selectedDates.clear();
    document.querySelectorAll(".calendar-day.selected").forEach(d => d.classList.remove("selected"));
    selectedSaleId = null;
    updateSalesDetails();
    animateSalesCounts();
});

// Toggle date selection
function toggleDateSelection(day) {
    const date = day.dataset.date;
    if (selectedDates.has(date)) {
        selectedDates.delete(date);
        day.classList.remove("selected");
    } else {
        selectedDates.add(date);
        day.classList.add("selected");
    }
    selectedSaleId = null;
    updateSalesDetails();
}

// Fetch and render sales details
async function updateSalesDetails() {
    const dates = Array.from(selectedDates).sort();
    const tbodySales = document.getElementById("sales-details-body");
    const tbodySubtotals = document.getElementById("subtotals-body");
    const salesDetailsHeading = document.getElementById("sales-details-heading");
    const storeId = document.getElementById("storeId").value;

    // Set heading for month or selected dates
    salesDetailsHeading.textContent = getSalesHeading();

    const query = new URLSearchParams();
    dates.forEach(d => query.append("dates", d));
    if (storeId && storeId != "0") query.append("storeId", storeId);

    const response = await fetch("/Reports/GetSalesForDates?" + query.toString());
    const result = await response.json();
    const { sales, subtotals } = result;

    // === SALES TABLE ===
    if (sales.length === 0) {
        tbodySales.innerHTML = `<tr><td colspan="5" class="text-center">No sales found for selected days</td></tr>`;
    } else {
        tbodySales.innerHTML = sales.map(s => {
            const value = (s.quantity * (s.unitPrice ?? 0)).toFixed(2);
            return `
            <tr class="sales-row" data-sale-id="${s.id}">
                <td>${s.product}</td>
                <td>${s.store}</td>
                <td>${s.saleDate}</td>
                <td class="text-end">${s.quantity}</td>
                <td class="text-end">R ${value}</td>
            </tr>`;
        }).join("");

        tbodySales.querySelectorAll("tr[data-sale-id]").forEach(row => {
            row.addEventListener("click", () => {
                const saleId = row.dataset.saleId;
                selectedSaleId = selectedSaleId === saleId ? null : saleId;

                tbodySales.querySelectorAll("tr").forEach(r => r.classList.remove("table-primary"));
                if (selectedSaleId) row.classList.add("table-primary");

                // Render subtotals and update heading for selected sale
                renderSubtotals(subtotals, sales);
                if (selectedSaleId) {
                    const sale = sales.find(s => s.id == selectedSaleId);
                    if (sale) {
                        salesDetailsHeading.textContent = `Sales Details (Sale #${sale.id} – ${sale.store}, ${sale.saleDate})`;
                    }
                } else {
                    salesDetailsHeading.textContent = getSalesHeading();
                }
            });
        });
    }

    renderSubtotals(subtotals, sales);
}

// Render subtotals and grand total
function renderSubtotals(subtotals, sales) {
    const tbodySubtotals = document.getElementById("subtotals-body");
    const grandQtyEl = document.getElementById("grand-total-qty");
    const grandValueEl = document.getElementById("grand-total-value");

    let filteredSubtotals;
    if (selectedSaleId) {
        const sale = sales.find(s => s.id == selectedSaleId);
        filteredSubtotals = sale ? [{
            Product: sale.product,
            TotalQuantity: sale.quantity,
            TotalValue: sale.quantity * sale.unitPrice
        }] : [];
    } else {
        const subtotalsMap = {};
        sales.forEach(s => {
            if (!subtotalsMap[s.product]) subtotalsMap[s.product] = { Product: s.product, TotalQuantity: 0, TotalValue: 0 };
            subtotalsMap[s.product].TotalQuantity += s.quantity;
            subtotalsMap[s.product].TotalValue += s.quantity * s.unitPrice;
        });
        filteredSubtotals = Object.values(subtotalsMap);
    }

    if (!filteredSubtotals.length) {
        tbodySubtotals.innerHTML = `<tr><td colspan="4" class="text-center">No subtotals yet</td></tr>`;
        grandQtyEl.textContent = 0;
        grandValueEl.textContent = "R 0.00";
        return;
    }

    let grandQty = 0;
    let grandValue = 0;

    tbodySubtotals.innerHTML = filteredSubtotals.map(st => {
        const valuePerItem = st.TotalQuantity > 0 ? (st.TotalValue / st.TotalQuantity).toFixed(2) : 0;
        grandQty += st.TotalQuantity;
        grandValue += st.TotalValue;
        return `
        <tr class="subtotal-row">
            <td>${st.Product}</td>
            <td class="text-end">${st.TotalQuantity}</td>
            <td class="text-end">R ${valuePerItem}</td>
            <td class="text-end">R ${st.TotalValue.toFixed(2)}</td>
        </tr>`;
    }).join("");

    grandQtyEl.textContent = grandQty;
    animateNumber(grandValueEl, grandValue);
}

// Calendar sales count animation
function animateSalesCounts() {
    document.querySelectorAll('.calendar-day').forEach(day => {
        const count = Number(day.dataset.count);
        const span = day.querySelector('.sales-count');
        const duration = 400;
        const stepTime = 20;
        const steps = duration / stepTime;
        let step = 0, current = 0;

        span.style.opacity = 0;
        span.textContent = '0';

        const interval = setInterval(() => {
            step++;
            current += count / steps;
            span.textContent = Math.round(current);
            span.style.opacity = step / steps;
            if (step >= steps) { span.textContent = count; clearInterval(interval); }
        }, stepTime);
    });
}

// Animate number helper
function animateNumber(el, target) {
    let current = parseFloat(el.textContent.replace(/[^\d.]/g, '')) || 0;
    const duration = 400;
    const steps = 20;
    let step = 0;
    const increment = (target - current) / steps;

    const interval = setInterval(() => {
        step++;
        current += increment;
        el.textContent = `R ${current.toFixed(2)}`;
        if (step >= steps) {
            el.textContent = `R ${target.toFixed(2)}`;
            clearInterval(interval);
        }
    }, duration / steps);
}

// Initialize animations
animateSalesCounts();

document.addEventListener("DOMContentLoaded", () => {
    updateSalesDetails();
});

function getSalesHeading() {
    const dates = Array.from(selectedDates).sort();
    const monthName = document.querySelector("select[name='month']").selectedOptions[0].text;
    const year = document.querySelector("select[name='year']").value;

    if (!dates.length) {
        return `Sales Details (All Sales for ${monthName} ${year})`;
    } else if (dates.length === 1) {
        return `Sales Details (${formatDate(dates[0])})`;
    } else {
        return `Sales Details (${formatDate(dates[0])} – ${formatDate(dates[dates.length - 1])})`;
    }
}

function formatDate(dateStr) {
    const d = new Date(dateStr);
    return d.toLocaleDateString(undefined, { day: 'numeric', month: 'short', year: 'numeric' });
}
