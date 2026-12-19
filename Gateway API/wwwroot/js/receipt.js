/**
 * KARAJAK AI - Receipt page. Reads GET /api/bookings/{id}/invoice (read-only: never creates a payment).
 * Ownership is enforced server-side from the JWT; this page only renders what the API returns.
 */
async function loadReceipt() {
    if (!requireAuth('Buyer')) return;

    const errorBox = document.getElementById('receipt-error');
    const card = document.getElementById('receipt-card');
    const printBtn = document.getElementById('print-btn');
    const bookingId = parseInt(new URLSearchParams(window.location.search).get('bookingId') || '', 10);

    const showError = (msg, canRetry) => {
        errorBox.textContent = msg + ' ';
        if (canRetry) {
            const retry = document.createElement('button');
            retry.type = 'button';
            retry.className = 'rc-btn';
            retry.textContent = 'إعادة المحاولة';
            retry.onclick = loadReceipt;
            errorBox.appendChild(retry);
        }
        errorBox.classList.remove('is-hidden');
        card.classList.add('is-hidden');
        printBtn.disabled = true;
    };

    errorBox.classList.add('is-hidden');

    if (!Number.isFinite(bookingId) || bookingId <= 0) {
        showError('رقم الحجز غير صالح.', false);
        return;
    }

    const res = await apiCall(`/bookings/${bookingId}/invoice`);
    if (!res) { showError('تعذر استرجاع الإيصال حالياً. يرجى المحاولة مجدداً (لن يتم إنشاء أي دفعة جديدة).', true); return; }
    if (res.status === 403) { showError('غير مصرح لك بعرض هذا الإيصال.', false); return; }
    if (res.status === 404) { showError('الحجز غير موجود.', false); return; }
    if (!res.ok) { showError('تعذر استرجاع الإيصال حالياً. يرجى المحاولة مجدداً (لن يتم إنشاء أي دفعة جديدة).', true); return; }

    const inv = await res.json().catch(() => null);
    if (!inv || !inv.transactionCode || inv.transactionCode === 'N/A') {
        showError('لا يوجد دفع مكتمل لهذا الحجز بعد، لذلك لا يتوفر إيصال.', false);
        return;
    }

    const set = (id, value) => { document.getElementById(id).textContent = value ?? '—'; };
    set('rc-invoice', inv.invoiceNumber);
    set('rc-booking', inv.bookingId);
    set('rc-txn', inv.transactionCode);
    set('rc-paid-date', inv.paymentDate);
    set('rc-buyer', inv.buyerName);
    set('rc-seller', inv.sellerName);
    set('rc-vehicle', inv.vehicle);
    set('rc-method', inv.paymentMethod);
    set('rc-handover-date', inv.handoverDate);
    set('rc-handover-time', inv.handoverTimeSlot);
    set('rc-location', inv.location);
    set('rc-subtotal', formatCurrency(inv.subtotal));
    set('rc-fee', formatCurrency(inv.processingFee));
    set('rc-tax', formatCurrency(inv.taxes));
    set('rc-total', formatCurrency(inv.totalAmount));

    card.classList.remove('is-hidden');
    printBtn.disabled = false;
    printBtn.onclick = () => window.print();
}

document.addEventListener('DOMContentLoaded', loadReceipt);
