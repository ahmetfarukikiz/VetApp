document.addEventListener('DOMContentLoaded', function () {
    const STORAGE_KEY = 'vetapp.sidebar.open';
    const root = document.documentElement;
    const toggleBtn = document.getElementById('sidebarToggleBtn');
    const backdrop = document.getElementById('sidebarBackdrop');

    // İlk boyama sonrası geçiş animasyonunu tekrar aktif et (sayfa geçişinde titreme önlenir)
    requestAnimationFrame(function () {
        root.classList.remove('sidebar-no-transition');
    });

    function syncAria() {
        if (toggleBtn) {
            toggleBtn.setAttribute('aria-expanded', root.classList.contains('sidebar-is-open') ? 'true' : 'false');
        }
    }

    function setSidebarOpen(isOpen, persist) {
        root.classList.toggle('sidebar-is-open', isOpen);
        syncAria();

        if (persist && window.innerWidth >= 992) {
            localStorage.setItem(STORAGE_KEY, isOpen ? 'true' : 'false');
        }

        if (typeof AOS !== 'undefined') {
            setTimeout(function () {
                AOS.refresh();
            }, 280);
        }
    }

    syncAria();

    if (toggleBtn) {
        toggleBtn.addEventListener('click', function () {
            const nextState = !root.classList.contains('sidebar-is-open');
            setSidebarOpen(nextState, true);
        });
    }

    if (backdrop) {
        backdrop.addEventListener('click', function () {
            setSidebarOpen(false, false);
        });
    }

    document.querySelectorAll('[data-sidebar-open]').forEach(function (el) {
        el.addEventListener('click', function () {
            const nextState = !root.classList.contains('sidebar-is-open');
            setSidebarOpen(nextState, true);
        });
    });

    document.querySelectorAll('[data-sidebar-close]').forEach(function (el) {
        el.addEventListener('click', function () {
            setSidebarOpen(false, true);
        });
    });

    // Yeni giriş, kayıt, çıkış veya hesap silme anında sol menü tercihini sıfırla ki her oturum varsayılan açık başlasın
    document.querySelectorAll(
        'form[action$="/Account/Login"], form[action$="/Account/Register"], form[action$="/Account/Logout"], form[action$="/Profile/DeleteAccount"]'
    ).forEach(function (form) {
        form.addEventListener('submit', function () {
            localStorage.removeItem(STORAGE_KEY);
        });
    });

    // AOS (Animate On Scroll) yüklüyse hafif ve akıcı kaydırma animasyonlarını başlat
    if (typeof AOS !== 'undefined') {
        AOS.init({
            duration: 600,
            easing: 'ease-out-cubic',
            once: true,
            offset: 60
        });
    }

    // Giriş / Kayıt formlarında şifre göster-gizle butonları
    document.querySelectorAll('[data-toggle-password]').forEach(function (button) {
        button.addEventListener('click', function () {
            const targetId = button.getAttribute('data-toggle-password');
            const input = document.getElementById(targetId);
            const icon = button.querySelector('i');
            if (!input || !icon) return;

            if (input.type === 'password') {
                input.type = 'text';
                icon.classList.remove('bi-eye');
                icon.classList.add('bi-eye-slash');
            } else {
                input.type = 'password';
                icon.classList.remove('bi-eye-slash');
                icon.classList.add('bi-eye');
            }
        });
    });

    // data-confirm özniteliğine sahip formlarda güvenli onay istemi (inline JS kaçış riskini önler)
    document.querySelectorAll('form[data-confirm]').forEach(function (form) {
        form.addEventListener('submit', function (event) {
            const message = form.getAttribute('data-confirm');
            if (message && !window.confirm(message)) {
                event.preventDefault();
            }
        });
    });

    // Başarı ve bilgi bildirimlerini (hata mesajları hariç) süre dolunca yumuşakça kapat
    document.querySelectorAll('[data-auto-dismiss]').forEach(function (alertEl) {
        const delay = parseInt(alertEl.getAttribute('data-auto-dismiss'), 10) || 5000;
        let timerId = null;

        function scheduleClose(ms) {
            clearTimeout(timerId);
            timerId = setTimeout(function () {
                if (!alertEl.isConnected) return;
                if (typeof bootstrap !== 'undefined' && bootstrap.Alert) {
                    bootstrap.Alert.getOrCreateInstance(alertEl).close();
                } else {
                    alertEl.remove();
                }
            }, ms);
        }

        alertEl.addEventListener('mouseenter', function () { clearTimeout(timerId); });
        alertEl.addEventListener('mouseleave', function () { scheduleClose(1500); });

        scheduleClose(delay);
    });

    // Sunucudan dönen doğrulama hatası varsa (özellikle sayfa altındaki şifre/hesap formları)
    // kullanıcıyı doğrudan hatalı alana kaydırıp odakla.
    const firstValidationError = document.querySelector(
        '.input-validation-error, .field-validation-error, .validation-summary-errors'
    );
    if (firstValidationError) {
        const scrollTarget = firstValidationError.closest('.vet-card') || firstValidationError;
        scrollTarget.scrollIntoView({ behavior: 'smooth', block: 'center' });

        const focusableInput = firstValidationError.matches('input, select, textarea')
            ? firstValidationError
            : scrollTarget.querySelector('.input-validation-error');
        if (focusableInput) {
            setTimeout(function () {
                focusableInput.focus({ preventScroll: true });
            }, 350);
        }
    }
});
