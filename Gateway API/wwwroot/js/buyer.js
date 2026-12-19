/**
 * KARAJAK AI - Buyer Experience Module
 * Handles: My Bookings & Invoices, Vehicle Checkout & Reservation.
 */

let allBuyerBookings = [];

// ─── BUYER DASHBOARD & BOOKINGS (Figure 5.43 & Figure 5.50) ───────────────────
async function initBuyerDashboard() {
    if (!requireAuth('Buyer')) return;
    const user = getUser();

    // Populate Sidebar User
    const nameEl = document.getElementById('sidebar-user-name');
    const avatarEl = document.getElementById('sidebar-user-avatar');
    if (nameEl && user) nameEl.innerText = user.fullName || 'Verified Buyer';
    if (avatarEl && user && user.profilePicture) avatarEl.src = user.profilePicture;

    try {
        const res = await apiCall(`/bookings/my?buyerId=${user.id}`);
        if (!res || !res.ok) return;

        allBuyerBookings = await res.json();
        renderBuyerBookings(allBuyerBookings);

    } catch (err) {
        console.error('[initBuyerDashboard]', err);
    }
}

function filterBookings(type) {
    // Update button states
    document.querySelectorAll('button[onclick^="filterBookings"]').forEach(btn => {
        btn.className = 'btn btn-outline btn-sm';
    });
    event?.target && (event.target.className = 'btn btn-primary btn-sm');

    if (type === 'all') {
        renderBuyerBookings(allBuyerBookings);
    } else if (type === 'Reserved') {
        renderBuyerBookings(allBuyerBookings.filter(b => b.bookingStatus === 'Pending' || b.bookingStatus === 'Approved'));
    } else if (type === 'Purchased') {
        renderBuyerBookings(allBuyerBookings.filter(b => b.bookingStatus === 'Paid' || b.bookingStatus === 'Completed'));
    }
}

function renderBuyerBookings(bookings) {
    const container = document.getElementById('buyer-bookings-container');
    if (!container) return;

    if (!bookings || bookings.length === 0) {
        container.innerHTML = `
            <div class="u-00a1b0">
                <div class="u-1790b3">🚗</div>
                <h3 class="u-d2850d">لا توجد حجوزات نشطة حالياً</h3>
                <p class="u-9077dc">تصفح أحدث السيارات الرياضية والفاخرة على سوق KARAJAK وابدأ رحلتك الآن.</p>
                <a href="/marketplace.html" class="btn btn-primary">تصفح سوق السيارات →</a>
            </div>
        `;
        return;
    }

    container.innerHTML = bookings.map(b => {
        const car = b.car;
        const img = (car && car.images && car.images.length > 0) ? car.images[0].imageUrl : 'https://images.unsplash.com/photo-1555215695-3004980ad54e?auto=format&fit=crop&w=400&q=80';
        const carTitle = car ? `${car.year} ${car.brand} ${car.model}` : 'Vehicle Reservation';
        const price = b.offerAmount || (car ? car.price : 0);
        const sellerName = (car && car.seller) ? car.seller.fullName : 'Verified Dealership';

        const isApproved = b.bookingStatus === 'Approved';
        const isPaid = b.bookingStatus === 'Paid' || b.bookingStatus === 'Completed';
        const isPending = b.bookingStatus === 'Pending';

        const statusClass = isPaid ? 'status-active' : (isApproved ? 'status-active' : (isPending ? 'status-pending' : 'status-rejected'));
        const statusLabel = isPaid ? 'PAID & CONFIRMED' : (isApproved ? 'APPROVED - READY TO PAY' : (isPending ? 'PENDING SELLER APPROVAL' : b.bookingStatus.toUpperCase()));

        let actionButton = '';
        if (isApproved) {
            actionButton = `<a href="/checkout.html?carId=${b.carId}&bookingId=${b.id}" class="btn btn-primary btn-sm u-6c6a2d">إتمام الدفع الآن ($${price.toLocaleString()}) ←</a>`;
        } else if (isPaid) {
            actionButton = `<a href="/receipt.html?bookingId=${b.id}" class="btn btn-outline btn-sm">عرض إيصال الدفع / تنزيل PDF 📄</a>`;
        } else if (isPending) {
            actionButton = `<span class="u-4b8e15">بانتظار موافقة المعرض على الحجز...</span>`;
        }

        return `
            <div class="u-cecacb">
                <img class="u-787512" src="${img}">
                <div class="u-89a2d9">
                    <div class="u-bcc9bf">
                        <div>
                            <span class="status-chip ${statusClass} u-9a48ec">${statusLabel}</span>
                            <h3 class="u-353eec">${carTitle}</h3>
                            <div class="u-182425">المعرض: ${sellerName}</div>
                        </div>
                        <div class="u-6599cf">
                            <div class="u-56fa09">${formatCurrency(price)}</div>
                            <div class="u-c9b4f7">رقم الحجز: #${b.id}</div>
                        </div>
                    </div>

                    <div class="u-d27c0b">
                        <div class="u-e83c6a">
                            📍 ${b.deliveryLocation || 'مركز تسليم KARAJAK - عمّان'} • 🕒 موعد التسليم: ${formatDate(b.scheduledHandoverDate || b.bookingDate)} (${b.scheduledTimeSlot || '09:00 AM'})
                        </div>
                        <div>
                            ${actionButton}
                        </div>
                    </div>
                </div>
            </div>
        `;
    }).join('');
}


// ─── CHECKOUT & SECURE PAYMENT (Figure 5.49 & 135 & 136) ───────────────────────
let checkoutCar = null;
let checkoutBookingId = null;
let uncertainPaymentBookingId = null;
let selectedHandoverTime = '09:00 AM';
let selectedPaymentMethod = 'Credit Card';

async function initCheckout() {
    if (!requireAuth('Buyer')) return;

    const urlParams = new URLSearchParams(window.location.search);
    const carId = urlParams.get('carId');
    checkoutBookingId = urlParams.get('bookingId');

    if (!carId && !checkoutBookingId) {
        showToast('يرجى اختيار مركبة أولاً للحجز.', 'error');
        setTimeout(() => window.location.href = '/marketplace.html', 1500);
        return;
    }

    try {
        const targetCarId = carId || 8;
        const res = await apiCall(`/cars/${targetCarId}`);
        if (!res || !res.ok) return;

        checkoutCar = await res.json();
        updateCheckoutSummary(checkoutCar);

        if (checkoutBookingId) {
            await syncSavedHandoverSlot(checkoutBookingId);
        }

    } catch (err) {
        console.error('[initCheckout]', err);
    }
}

// "04:00 PM" -> "04:00 م" (Arabic AM/PM markers); unknown formats are returned unchanged
function formatTimeSlot(slot) {
    if (!slot) return '';
    return String(slot).replace(/\s*AM$/i, ' ص').replace(/\s*PM$/i, ' م');
}

// Existing bookings already store their handover slot; reflect it and lock the picker
async function syncSavedHandoverSlot(bookingId) {
    try {
        const invRes = await apiCall(`/bookings/${bookingId}/invoice`);
        if (!invRes || !invRes.ok) return;
        const inv = await invRes.json();
        if (!inv || !inv.handoverTimeSlot) return;
        selectedHandoverTime = inv.handoverTimeSlot;
        document.querySelectorAll('.time-slot-btn').forEach(btn => {
            const isSaved = (btn.getAttribute('onclick') || '').includes(`'${inv.handoverTimeSlot}'`);
            btn.classList.toggle('active', isSaved);
            btn.disabled = true;
        });
    } catch (_) {
        // keep default picker behaviour if the booking cannot be read
    }
}

function updateCheckoutSummary(car) {
    if (!car) return;

    const img = (car.images && car.images.length > 0) ? car.images[0].imageUrl : 'https://images.unsplash.com/photo-1541348263662-e0c82661ba75?auto=format&fit=crop&w=600&q=80';
    const carImgEl = document.getElementById('order-car-img');
    const titleEl = document.getElementById('order-car-title');
    const priceEl = document.getElementById('order-price');
    const taxesEl = document.getElementById('order-taxes');
    const totalEl = document.getElementById('order-total');
    const step2Total = document.getElementById('step2-total');

    if (carImgEl) carImgEl.src = img;
    if (titleEl) titleEl.innerText = `${car.year} ${car.brand} ${car.model}`;

    const basePrice = car.price || 54200;
    const taxes = Math.round(basePrice * 0.06 * 100) / 100;
    const total = basePrice + 450 + taxes;

    if (priceEl) priceEl.innerText = formatCurrency(basePrice);
    if (taxesEl) taxesEl.innerText = formatCurrency(taxes);
    if (totalEl) totalEl.innerText = formatCurrency(total);
    if (step2Total) step2Total.innerText = formatCurrency(total);
}

function setTime(time, btn) {
    selectedHandoverTime = time;
    document.querySelectorAll('.time-slot-btn').forEach(b => b.classList.remove('active'));
    btn.classList.add('active');
}

function setPaymentMethod(method, tab) {
    selectedPaymentMethod = method;
    document.querySelectorAll('.payment-tab').forEach(t => t.classList.remove('active'));
    tab.classList.add('active');
}

async function executeCheckoutPayment() {
    const user = getUser();
    if (!user) return;

    const payBtn = document.querySelector('button[onclick="executeCheckoutPayment()"]');
    const originalBtnText = payBtn ? (payBtn.dataset.originalText || payBtn.innerText || 'تأكيد ودفع الحجز الآن ←') : 'تأكيد ودفع الحجز الآن ←';
    if (payBtn) {
        payBtn.dataset.originalText = originalBtnText;
        payBtn.disabled = true;
        payBtn.innerText = 'جاري معالجة الدفع الآمن...';
    }

    const restorePayButton = () => {
        if (payBtn) {
            payBtn.disabled = false;
            payBtn.innerText = originalBtnText;
        }
    };

    const readErrorMessage = async (res, fallbackMsg) => {
        if (!res || typeof res.json !== 'function') return fallbackMsg;
        try {
            const errBody = await res.json();
            if (errBody && typeof errBody.message === 'string' && errBody.message.trim()) {
                return errBody.message.trim();
            }
            if (errBody && typeof errBody.title === 'string' && errBody.title.trim()) {
                return errBody.title.trim();
            }
        } catch (_) {
            // ignore non-JSON error body
        }
        return fallbackMsg;
    };

    try {
        let bookingIdToPay = checkoutBookingId;

        // If no booking was created in advance, create an instant-checkout booking first
        if (!bookingIdToPay) {
            if (!checkoutCar || !checkoutCar.id) {
                showToast('يرجى اختيار مركبة صالحة قبل إتمام الدفع.', 'error');
                restorePayButton();
                return;
            }

            const bookingRes = await apiCall(`/bookings?buyerId=${user.id}`, 'POST', {
                carId: checkoutCar.id,
                scheduledHandoverDate: new Date(Date.now() + 86400000 * 3).toISOString(),
                scheduledTimeSlot: selectedHandoverTime,
                deliveryLocation: 'KARAJAK Delivery Center - Amman',
                offerAmount: checkoutCar.price,
                paymentMethod: selectedPaymentMethod,
                isInstantPurchase: true,
                notes: 'Booking created via Instant Checkout.'
            });

            if (!bookingRes || !bookingRes.ok) {
                const msg = await readErrorMessage(bookingRes, 'تعذر إنشاء الحجز لهذه المركبة. يرجى المحاولة مجدداً.');
                showToast(msg, 'error');
                restorePayButton();
                return;
            }

            let bData = null;
            if (typeof bookingRes.json === 'function') {
                try {
                    bData = await bookingRes.json();
                } catch (_) {
                    bData = null;
                }
            }

            bookingIdToPay = bData && (bData.bookingId || bData.id);
            if (!bookingIdToPay) {
                showToast('لم يتم استلام رقم حجز صالح من الخادم.', 'error');
                restorePayButton();
                return;
            }

            checkoutBookingId = String(bookingIdToPay);
        }

        const parsedBookingId = parseInt(bookingIdToPay, 10);
        if (!Number.isFinite(parsedBookingId) || parsedBookingId <= 0) {
            showToast('رقم الحجز غير صالح لإتمام عملية الدفع.', 'error');
            restorePayButton();
            return;
        }

        // If retrying after a lost/uncertain payment response for this exact booking, reconcile status first
        let confirmedTxnCode = null;
        if (uncertainPaymentBookingId === String(parsedBookingId)) {
            const invoiceRes = await apiCall(`/bookings/${parsedBookingId}/invoice`);
            if (invoiceRes && invoiceRes.ok && typeof invoiceRes.json === 'function') {
                try {
                    const inv = await invoiceRes.json();
                    if (inv && inv.status === 'Completed' && inv.transactionCode && inv.transactionCode !== 'N/A') {
                        confirmedTxnCode = inv.transactionCode;
                        uncertainPaymentBookingId = null;
                    }
                } catch (_) {
                    // proceed to idempotent checkout retry
                }
            }
        }

        // Process real payment transaction when not already confirmed via reconciliation
        if (!confirmedTxnCode) {
            const paymentRes = await apiCall('/payments/checkout', 'POST', {
                bookingId: parsedBookingId,
                paymentMethod: selectedPaymentMethod,
                cardholderName: user.fullName || 'Jonathan Doe',
                cardNumber: '4532 8820 9011 4421'
            });

            if (!paymentRes) {
                uncertainPaymentBookingId = String(parsedBookingId);
                showToast('تعذر التحقق من استجابة بوابة الدفع. يمكنك إعادة المحاولة بأمان.', 'error');
                restorePayButton();
                return;
            }

            if (!paymentRes.ok) {
                uncertainPaymentBookingId = null;
                const msg = await readErrorMessage(paymentRes, 'فشلت عملية الدفع. يرجى مراجعة حالة الحجز والمحاولة مجدداً.');
                showToast(msg, 'error');
                restorePayButton();
                return;
            }

            let pData = null;
            if (typeof paymentRes.json === 'function') {
                try {
                    pData = await paymentRes.json();
                } catch (_) {
                    pData = null;
                }
            }

            if (pData && (pData.success === false || pData.paymentStatus === 'PendingConfirmation' || pData.paymentStatus === 'Failed')) {
                uncertainPaymentBookingId = pData.paymentStatus === 'PendingConfirmation' ? String(parsedBookingId) : null;
                showToast(pData.message || 'لم يكتمل تأكيد عملية الدفع بعد. يرجى إعادة المحاولة.', 'error');
                restorePayButton();
                return;
            }

            uncertainPaymentBookingId = null;
            confirmedTxnCode = (pData && (pData.transactionCode || pData.transactionRef)) || 'CONFIRMED';
        }

        showToast('✅ تم تأكيد عملية الدفع والحجز بنجاح!');

        // Update Step 3 confirmation box details
        if (checkoutCar) {
            const step3H1 = document.querySelector('#step-3-content h4');
            if (step3H1) step3H1.innerText = `${checkoutCar.year} ${checkoutCar.brand} ${checkoutCar.model}`;
            const step3Price = document.querySelector('#step3-price');
            if (step3Price) step3Price.innerText = formatCurrency(checkoutCar.price);
        }

        // Render pickup details from the saved booking (single source of truth), never a guessed slot
        const step3Time = document.getElementById('step3-time');
        const step3Date = document.getElementById('step3-date');
        const step3Location = document.getElementById('step3-location');
        let savedSlot = null;
        try {
            const confRes = await apiCall(`/bookings/${parsedBookingId}/invoice`);
            if (confRes && confRes.ok && typeof confRes.json === 'function') {
                const conf = await confRes.json();
                savedSlot = conf && conf.handoverTimeSlot;
                if (step3Date && conf && conf.handoverDate && conf.handoverDate !== 'Pending Schedule') step3Date.innerText = conf.handoverDate;
                if (step3Location && conf && conf.location) step3Location.innerText = conf.location;
            }
        } catch (_) {
            // fall through to pending label
        }
        if (step3Time) step3Time.innerText = savedSlot ? formatTimeSlot(savedSlot) : 'قيد التأكيد';

        nextStep(3);

    } catch (err) {
        console.error('[executeCheckoutPayment]', err);
        showToast('تعذر إتمام الدفع. يرجى المحاولة لاحقاً.', 'error');
        restorePayButton();
    }
}
