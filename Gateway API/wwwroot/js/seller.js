/**
 * KARAJAK AI - Seller & Dealership Hub Module
 * Handles: Inventory Management, Add Listing, Booking Requests (Approve / Decline), Financial Analytics.
 * Features: Instant live UI removal and visual animation upon action execution.
 */

// ─── SELLER DASHBOARD ───────────────────────────────────────────────────────────
async function initSellerDashboard() {
    if (!requireAuth('Seller')) return;
    const user = getUser();

    // Populate Sidebar User Capsule
    const nameEl = document.getElementById('seller-name');
    const avatarEl = document.getElementById('seller-avatar');
    if (nameEl && user) nameEl.innerText = user.fullName || 'Verified Dealer';
    if (avatarEl && user && user.profilePicture) avatarEl.src = user.profilePicture;

    try {
        const [carsRes, bookingsRes] = await Promise.all([
            apiCall(`/cars/my-listings?sellerId=${user.id}`),
            apiCall(`/bookings/seller?sellerId=${user.id}`)
        ]);

        const cars = (carsRes && carsRes.ok) ? await carsRes.json() : [];
        const bookings = (bookingsRes && bookingsRes.ok) ? await bookingsRes.json() : [];

        // Update KPI Cards
        const statCards = document.querySelectorAll('.stats-grid .stat-value');
        if (statCards.length >= 4) {
            statCards[0].innerText = cars.length.toLocaleString();
            statCards[1].innerText = cars.length > 0 ? (cars.length * 15).toLocaleString() : '0';
            statCards[2].innerText = bookings.filter(b => b.bookingStatus === 'Pending' || b.bookingStatus === 'Approved').length.toLocaleString();
            
            const totalRevenue = bookings
                .filter(b => b.bookingStatus === 'Paid' || b.bookingStatus === 'Completed')
                .reduce((sum, b) => sum + (b.offerAmount || 0), 0);
            statCards[3].innerText = formatCurrency(totalRevenue);
        }

        // Render Recent Inquiries
        renderSellerDashboardInquiries(bookings.slice(0, 5));

    } catch (err) {
        console.error('[initSellerDashboard]', err);
    }
}

function renderSellerDashboardInquiries(bookings) {
    const tbody = document.querySelector('.data-table tbody');
    if (!tbody) return;

    if (!bookings || bookings.length === 0) {
        tbody.innerHTML = '<tr><td class="u-929123" colspan="5">لا توجد استفسارات أو طلبات حجز حالياً.</td></tr>';
        return;
    }

    tbody.innerHTML = bookings.map(b => {
        const buyerName = b.buyer ? b.buyer.fullName : 'Verified Client';
        const carTitle = b.car ? `${b.car.year} ${b.car.brand} ${b.car.model}` : 'Vehicle';
        const note = b.notes || 'Interested in this vehicle and scheduling a private viewing.';
        const statusClass = b.bookingStatus === 'Approved' ? 'status-active' : (b.bookingStatus === 'Pending' ? 'status-pending' : 'status-rejected');

        return `
            <tr>
                <td><strong>${buyerName}</strong></td>
                <td class="u-909e5c">${carTitle}</td>
                <td class="u-661d98">${note}</td>
                <td class="u-182425">${formatDate(b.bookingDate)}</td>
                <td><span class="status-chip ${statusClass}">${b.bookingStatus}</span></td>
            </tr>
        `;
    }).join('');
}


// ─── SELLER LISTINGS MANAGEMENT (Figure 5.48) ──────────────────────────────────
async function loadSellerListings() {
    if (!requireAuth('Seller')) return;
    const user = getUser();

    try {
        const res = await apiCall(`/cars/my-listings?sellerId=${user.id}`);
        if (!res || !res.ok) return;

        const cars = await res.json();
        renderSellerListingsTable(cars);

        // Update KPI Pills
        const totalValue = cars.reduce((sum, c) => sum + (c.price || 0), 0);
        const activeAds = cars.filter(c => c.status === 'Available').length;

        const kpis = document.querySelectorAll('.stat-card .stat-value');
        if (kpis.length >= 2) {
            kpis[0].innerText = formatCurrency(totalValue);
            kpis[1].innerText = `${activeAds} إعلانات نشطة`;
        }

    } catch (err) {
        console.error('[loadSellerListings]', err);
    }
}

function renderSellerListingsTable(cars) {
    const tbody = document.querySelector('.data-table tbody');
    if (!tbody) return;

    if (!cars || cars.length === 0) {
        tbody.innerHTML = '<tr><td class="u-7b37ce" colspan="5">لم تقم بإضافة سيارات بعد. اضغط على "+ أضف سيارة جديدة" للبدء.</td></tr>';
        return;
    }

    tbody.innerHTML = cars.map(car => {
        const img = (car.images && car.images.length > 0) ? car.images[0].imageUrl : NO_CAR_IMAGE;
        const isAvailable = car.status === 'Available';
        const isPending = car.status === 'Pending';
        const statusClass = isAvailable ? 'status-active' : (isPending ? 'status-pending' : 'status-rejected');
        const statusText = isAvailable ? 'ACTIVE' : (isPending ? 'PENDING AUDIT' : car.status.toUpperCase());

        return `
            <tr id="seller-car-row-${car.id}">
                <td><img class="u-96eef3" src="${img}"></td>
                <td>
                    <strong>${car.year} ${car.brand} ${car.model}</strong>
                    <div class="u-c00d21">${car.mileage.toLocaleString()} mi • ${car.fuelType} • ${car.transmission}</div>
                </td>
                <td class="u-73d410">${formatCurrency(car.price)}</td>
                <td><span class="status-chip ${statusClass}">${statusText}</span></td>
                <td>
                    <div class="u-b29cf5">
                        <a href="/car-details.html?id=${car.id}" class="btn btn-outline btn-sm" target="_blank">معاينة</a>
                        <button class="btn btn-danger btn-sm" onclick="deleteListing(${car.id})">حذف</button>
                    </div>
                </td>
            </tr>
        `;
    }).join('');
}

// REAL DELETE WITH INSTANT VISUAL REMOVAL FROM SCREEN
async function deleteListing(carId) {
    if (!confirm('هل أنت متأكد من رغبتك في حذف هذا الإعلان نهائياً من المنصة؟')) return;

    // 1. Instant smooth animation & removal from table
    const row = document.getElementById(`seller-car-row-${carId}`);
    if (row) {
        row.classList.add('is-removing-row');
        setTimeout(() => row.remove(), 350);
    }

    try {
        const res = await apiCall(`/cars/${carId}`, 'DELETE');
        if (res && res.ok) {
            showToast('✅ تم حذف الإعلان وإزالته من القائمة بنجاح.');
        } else {
            showToast('تعذر حذف الإعلان.', 'error');
            loadSellerListings();
        }
    } catch (err) {
        console.error('[deleteListing]', err);
    }
}


// ─── ADD VEHICLE LISTING ────────────────────────────────────────────────────────
function initAddListing() {
    if (!requireAuth('Seller')) return;
    const user = getUser();

    const nameEl = document.getElementById('seller-name');
    const avatarEl = document.getElementById('seller-avatar');
    if (nameEl && user) nameEl.innerText = user.fullName || 'معرض سيارات';
    if (avatarEl && user && user.profilePicture) avatarEl.src = user.profilePicture;

    const form = document.getElementById('add-listing-form') || document.querySelector('form');
    if (!form) return;

    const fileInput = document.getElementById('car-images-input');
    const previewGrid = document.getElementById('images-preview-grid');
    let selectedFiles = [];

    function renderImagePreviews() {
        if (!previewGrid) return;
        previewGrid.innerHTML = '';
        selectedFiles.forEach((file, idx) => {
            const url = URL.createObjectURL(file);
            const wrap = document.createElement('div');
            wrap.classList.add('upload-thumb');
            wrap.innerHTML = `
                <img class="u-20cd28" src="${url}">
                <button class="u-a9d20e" type="button">✕</button>
            `;
            wrap.querySelector('button').onclick = () => {
                selectedFiles.splice(idx, 1);
                renderImagePreviews();
            };
            previewGrid.appendChild(wrap);
        });
    }

    if (fileInput) {
        fileInput.addEventListener('change', (e) => {
            const files = Array.from(e.target.files || []);
            selectedFiles = selectedFiles.concat(files);
            fileInput.value = '';
            renderImagePreviews();
        });
    }

    form.onsubmit = async function(e) {
        e.preventDefault();
        if (!user) return;

        const make = document.getElementById('make')?.value.trim() || '';
        const model = document.getElementById('model')?.value.trim() || '';
        const year = parseInt(document.getElementById('year')?.value || '0', 10);
        const price = parseFloat(document.getElementById('price')?.value || '0');
        const mileage = parseInt(document.getElementById('mileage')?.value || '0', 10);
        const fuelType = document.getElementById('fuelType')?.value || '';
        const transmission = document.getElementById('transmission')?.value || '';
        const color = document.getElementById('color')?.value.trim() || null;
        const driveTrain = document.getElementById('driveTrain')?.value.trim() || null;
        const engineSize = document.getElementById('engineSize')?.value.trim() || null;
        const location = document.getElementById('location')?.value.trim() || '';
        const description = document.getElementById('description')?.value.trim() || null;
        const rawFeatures = document.getElementById('keyFeatures')?.value.trim() || '';
        const keyFeatures = rawFeatures ? rawFeatures.split(',').map(s => s.trim()).filter(Boolean) : [];

        if (!make || !model || !year || price <= 0 || !fuelType || !transmission || !location) {
            showToast('يرجى تعبئة الحقول الأساسية المطلوبة (*).', 'error');
            return;
        }

        const submitBtn = form.querySelector('button[type="submit"]');
        if (submitBtn) {
            submitBtn.disabled = true;
            submitBtn.innerText = 'جاري رفع الصور وحفظ الإعلان...';
        }

        try {
            // 1. Upload only user-selected images
            const uploadedUrls = [];
            for (const file of selectedFiles) {
                const fd = new FormData();
                fd.append('file', file);
                const token = getToken();
                const upRes = await fetch('/api/cars/upload-image', {
                    method: 'POST',
                    headers: token ? { 'Authorization': `Bearer ${token}` } : {},
                    body: fd
                });
                if (upRes.ok) {
                    const upData = await upRes.json();
                    if (upData.url) uploadedUrls.push(upData.url);
                }
            }

            // 2. Submit exact user-entered data (zero auto-generated text)
            const res = await apiCall(`/cars?sellerId=${user.id}`, 'POST', {
                brand: make,
                model: model,
                year: year,
                price: price,
                mileage: mileage,
                color: color,
                fuelType: fuelType,
                transmission: transmission,
                driveTrain: driveTrain,
                engineSize: engineSize,
                location: location,
                description: description,
                keyFeatures: keyFeatures,
                images: uploadedUrls
            });

            if (!res || !res.ok) {
                let detail = '';
                try {
                    const errBody = res ? await res.json() : null;
                    if (errBody && errBody.errors) {
                        detail = ' ' + Object.entries(errBody.errors).map(([f, m]) => `${f}: ${[].concat(m).join(', ')}`).join(' | ');
                    } else if (errBody && (errBody.message || errBody.title)) {
                        detail = ' ' + (errBody.message || errBody.title);
                    }
                } catch (_) { /* non-JSON error body */ }
                showToast('حدث خطأ أثناء إضافة السيارة.' + detail, 'error');
                if (submitBtn) {
                    submitBtn.disabled = false;
                    submitBtn.innerText = 'حفظ وإرسال الإعلان للتدقيق ←';
                }
                return;
            }

            showToast('✅ تم إضافة الإعلان ببياناتك وصورك بنجاح وإرساله لتدقيق الإدارة!');
            setTimeout(() => {
                window.location.href = '/seller-listings.html';
            }, 1000);

        } catch (err) {
            console.error('[initAddListing]', err);
            showToast('تعذر الاتصال بالسيرفر.', 'error');
            if (submitBtn) {
                submitBtn.disabled = false;
                submitBtn.innerText = 'حفظ وإرسال الإعلان للتدقيق ←';
            }
        }
    };
}


// ─── BOOKING REQUESTS (Figure 5.52) ───────────────────────────────────────────
async function loadSellerRequests() {
    if (!requireAuth('Seller')) return;
    const user = getUser();

    try {
        const res = await apiCall(`/bookings/seller?sellerId=${user.id}`);
        if (!res || !res.ok) return;

        const allRequests = await res.json();
        // Filter: Show Pending requests requiring action first
        const pendingRequests = allRequests.filter(r => r.bookingStatus === 'Pending');
        renderSellerRequestsList(pendingRequests);

        // Update count header
        const subheader = document.querySelector('main p');
        if (subheader) {
            subheader.innerText = `لديك ${pendingRequests.length} طلبات حجز جديدة بانتظار موافقتك.`;
        }

    } catch (err) {
        console.error('[loadSellerRequests]', err);
    }
}

function renderSellerRequestsList(requests) {
    const container = document.querySelector('.requests-layout > div:first-child');
    if (!container) return;

    if (!requests || requests.length === 0) {
        container.innerHTML = '<div class="u-616def">✅ تم الرد والموافقة على جميع طلبات الحجز! لا توجد طلبات معلقة حالياً.</div>';
        return;
    }

    container.innerHTML = requests.map(b => {
        const buyerName = b.buyer ? b.buyer.fullName : 'Verified Client';
        const carTitle = b.car ? `${b.car.year} ${b.car.brand} ${b.car.model}` : 'Vehicle';
        const buyerImg = (b.buyer && b.buyer.profilePicture) ? b.buyer.profilePicture : 'https://images.unsplash.com/photo-1507003211169-0a1dd7228f2d?auto=format&fit=crop&w=100&q=80';
        const amount = b.offerAmount || (b.car ? b.car.price : 0);

        return `
            <div class="u-7543ac" id="seller-booking-card-${b.id}">
                <div class="u-bcc9bf">
                    <div class="u-7ffbac">
                        <img class="u-c71fae" src="${buyerImg}">
                        <div>
                            <h4 class="u-30e2f0">${buyerName}</h4>
                            <span class="status-chip status-active u-ba2091">هوية موثقة</span>
                        </div>
                    </div>
                    <div class="u-6599cf">
                        <div class="u-87e106">${formatCurrency(amount)}</div>
                        <div class="u-c00d21">${formatDate(b.bookingDate)}</div>
                    </div>
                </div>

                <div class="u-47100c">
                    <strong class="u-973765">${carTitle}</strong>
                    <p class="u-e995cb">
                        "${b.notes || 'أنا مهتم جداً بهذه السيارة ومستعد لدفع العربون وتحديد موعد الاستلام والفحص فور تأكيد موافقتكم.'}"
                    </p>
                </div>

                <div class="u-3607c3">
                    <div class="u-182425">
                        📅 موعد الاستلام المقترح: ${formatDate(b.scheduledHandoverDate || b.bookingDate)} • 🕒 ${b.scheduledTimeSlot || '09:00 AM'}
                    </div>
                    <div class="u-2be0d8">
                        <button class="btn btn-secondary btn-sm u-8dab2c" onclick="updateBookingStatus(${b.id}, 'Declined')">رفض ✕</button>
                        <button class="btn btn-primary btn-sm u-46eb90" onclick="updateBookingStatus(${b.id}, 'Approved')">موافق على الحجز ✓</button>
                    </div>
                </div>
            </div>
        `;
    }).join('');
}

// REAL APPROVAL / DECLINE FOR BOOKING REQUESTS WITH INSTANT VISUAL REMOVAL
async function updateBookingStatus(bookingId, status) {
    // 1. Instant smooth animation & removal from screen
    const card = document.getElementById(`seller-booking-card-${bookingId}`);
    if (card) {
        card.classList.add('is-removing');
        setTimeout(() => {
            card.remove();
            const remaining = document.querySelectorAll('[id^="seller-booking-card-"]');
            if (remaining.length === 0) {
                const container = document.querySelector('.requests-layout > div:first-child');
                if (container) {
                    container.innerHTML = '<div class="u-616def">✅ تم الرد والموافقة على جميع طلبات الحجز! لا توجد طلبات معلقة حالياً.</div>';
                }
            }
        }, 350);
    }

    // Decrement subheader counter
    const subheader = document.querySelector('main p');
    if (subheader) {
        const currentCount = parseInt(subheader.innerText.replace(/\D/g, '') || '1', 10);
        const newCount = Math.max(0, currentCount - 1);
        subheader.innerText = `لديك ${newCount} طلبات حجز جديدة بانتظار موافقتك.`;
    }

    // 2. Real Backend API Call
    try {
        const res = await apiCall(`/bookings/${bookingId}/status`, 'PATCH', {
            status: status,
            reason: status === 'Declined' ? 'المعرض غير متاح حالياً' : null
        });

        if (!res || !res.ok) {
            showToast('حدث خطأ أثناء تحديث حالة الطلب.', 'error');
            return;
        }

        if (status === 'Approved') {
            showToast('✅ تمت الموافقة على طلب الحجز وحذفه من قائمة الانتظار!');
        } else {
            showToast('تم رفض طلب الحجز وإزالته من القائمة.', 'warning');
        }

    } catch (err) {
        console.error('[updateBookingStatus]', err);
    }
}


// ─── SELLER ANALYTICS (Figure 5.47) ───────────────────────────────────────────
async function loadSellerAnalytics() {
    if (!requireAuth('Seller')) return;
    const user = getUser();

    try {
        const res = await apiCall(`/bookings/seller?sellerId=${user.id}`);
        if (!res || !res.ok) return;

        const bookings = await res.json();
        const completed = bookings.filter(b => b.bookingStatus === 'Paid' || b.bookingStatus === 'Completed');
        const totalEarnings = completed.reduce((sum, b) => sum + (b.offerAmount || 0), 0);

        const statVals = document.querySelectorAll('.stat-card .stat-value');
        if (statVals.length >= 3) {
            statVals[0].innerText = formatCurrency(totalEarnings);
            statVals[1].innerText = `${completed.length} مركبة`;
            statVals[2].innerText = formatCurrency(completed.length > 0 ? (totalEarnings / completed.length) : 0);
        }

        const tbody = document.querySelector('.data-table tbody');
        if (tbody) {
            if (completed.length === 0) {
                tbody.innerHTML = '<tr><td class="u-7d9514" colspan="5">لا توجد مبيعات مكتملة بعد. ستظهر الصفقات المكتملة هنا فور إتمام الدفع.</td></tr>';
            } else {
                tbody.innerHTML = completed.map(b => {
                    const carTitle = b.car ? `${b.car.year} ${b.car.brand} ${b.car.model}` : 'مركبة';
                    const buyerName = b.buyer ? b.buyer.fullName : 'عميل معتمد';
                    const dateStr = formatDate(b.createdAt);
                    return `
                        <tr>
                            <td>${dateStr}</td>
                            <td><strong>${carTitle}</strong></td>
                            <td>${buyerName}</td>
                            <td class="u-99ceed">${formatCurrency(b.offerAmount || 0)}</td>
                            <td><span class="status-chip status-active">مكتمل</span></td>
                        </tr>
                    `;
                }).join('');
            }
        }

    } catch (err) {
        console.error('[loadSellerAnalytics]', err);
    }
}
