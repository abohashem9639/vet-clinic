// PatiCare — küçük arayüz davranışları (jQuery)
$(function () {
    // Bildirim kapatma
    $(document).on('click', '[data-dismiss-notice]', function () {
        $(this).closest('.notice').remove();
    });

    // Telefonda kenar menüsü
    var $sidebar = $('#sidebar');
    var $toggle = $('[data-menu-open]');
    function setMenu(open) {
        $sidebar.toggleClass('is-open', open);
        $toggle.attr('aria-expanded', open ? 'true' : 'false');
        $('body').css('overflow', open ? 'hidden' : '');
        if (open) { $sidebar.find('.nav-item').first().trigger('focus'); }
    }
    $toggle.on('click', function () { setMenu(true); });
    $('[data-menu-close]').on('click', function () { setMenu(false); $toggle.trigger('focus'); });
    $(document).on('keydown', function (e) {
        if (e.key === 'Escape' && $sidebar.hasClass('is-open')) { setMenu(false); $toggle.trigger('focus'); }
    });

    // Hizmet formu: sahiplerin göreceği satırın canlı önizlemesi
    var $preview = $('[data-service-preview]');
    if ($preview.length) {
        var tl = new Intl.NumberFormat('tr-TR', { minimumFractionDigits: 2, maximumFractionDigits: 2 });
        var update = function () {
            var name = $.trim($('#Name').val()) || 'Hizmet adı';
            var minutes = parseInt($('#DurationMinutes').val(), 10);
            var price = parseFloat(String($('#Price').val()).replace(',', '.'));
            var desc = $.trim($('#Description').val());
            $preview.find('.p-name').text(name);
            $preview.find('.p-meta').text(
                (isNaN(minutes) ? '— dk' : minutes + ' dk') + ' · ' + (isNaN(price) ? '— ₺' : tl.format(price) + ' ₺'));
            $preview.find('.p-desc').text(desc).toggle(desc.length > 0);
            var active = $('#IsActive').is(':checked');
            $preview.find('.preview-card').toggleClass('is-off', !active);
            $preview.find('.note').text(active
                ? 'Aktif: üyeler randevu alırken bu hizmeti seçebilir.'
                : 'Pasif: yeni randevularda listelenmez, eski randevular korunur.');
        };
        $('#Name, #DurationMinutes, #Price, #Description, #IsActive').on('input change', update);
        update();
    }
});

// Herkese açık site: bölüm girişleri ve hizmet önizlemesi
$(function () {
    var reduce = window.matchMedia('(prefers-reduced-motion: reduce)').matches;

    // Ekrana giren öğeler yumuşakça yerine oturur (şema kapsülleri dahil)
    var targets = document.querySelectorAll('[data-reveal]');
    if (reduce || !('IntersectionObserver' in window)) {
        targets.forEach(function (el) { el.classList.add('is-in'); });
    } else {
        var io = new IntersectionObserver(function (entries) {
            entries.forEach(function (e) {
                if (e.isIntersecting) { e.target.classList.add('is-in'); io.unobserve(e.target); }
            });
        }, { rootMargin: '0px 0px -8% 0px', threshold: 0.12 });
        targets.forEach(function (el) { io.observe(el); });
    }

    // Hizmet satırına gelince fotoğraf sabit çerçevede belirir (240ms geçiş)
    var $list = $('[data-preview-list]');
    if ($list.length) {
        var $a = $list.find('.mf-a'), $b = $list.find('.mf-b'), current = $a.attr('src');
        var show = function ($item) {
            var src = $item.data('img');
            $list.find('.menu-item').removeClass('is-current');
            $item.addClass('is-current');
            if (!src || src === current) { return; }
            var $on = $a.hasClass('is-on') ? $a : $b, $off = $on.is($a) ? $b : $a;
            $off.attr('src', src).addClass('is-on');
            $on.removeClass('is-on');
            current = src;
        };
        $list.on('mouseenter focusin', '.menu-item', function () { show($(this)); });
        // Fotoğrafları önceden yükle
        $list.find('.menu-item').each(function () { var i = new Image(); i.src = $(this).data('img'); });
    }
});

// Hekim çalışma saatleri: "Çalışıyor" kapalıyken saat alanları pasifleşir (gönderilmez).
$(function () {
    $('[data-hours-row]').each(function () {
        var row = $(this), toggle = row.find('[data-hours-toggle]');
        if (!toggle.length) return;
        var sync = function () {
            var on = toggle.is(':checked');
            row.toggleClass('is-off', !on);
            row.find('input[type=time]').prop('disabled', !on);
        };
        toggle.on('change', sync);
        sync();
    });
});

const photoInput = document.querySelector('.photo-field input[type=file]');
if (photoInput) {
    const preview = document.getElementById('pet-preview');
    const original = preview.getAttribute('src');
    const remove = document.getElementById('RemovePhoto');
    let url;
    function refreshPhoto() {
        if (url) URL.revokeObjectURL(url);
        const file = photoInput.files[0];
        const tooLarge = file && file.size > Number(photoInput.dataset.maxBytes);
        photoInput.setCustomValidity(tooLarge ? 'En fazla 5 MB boyutunda bir fotoğraf seçin.' : '');
        url = file && !tooLarge ? URL.createObjectURL(file) : null;
        preview.hidden = remove?.checked || !(url || original);
        if (!preview.hidden) preview.src = url || original;
        if (tooLarge) photoInput.reportValidity();
    }
    photoInput.addEventListener('change', () => {
        if (remove && photoInput.files.length) remove.checked = false;
        refreshPhoto();
    });
    remove?.addEventListener('change', () => {
        if (remove.checked) photoInput.value = '';
        refreshPhoto();
    });
}

document.querySelectorAll('button[data-copy]').forEach(button => {
    const field = document.getElementById(button.dataset.copy);
    const status = document.getElementById('copy-status');
    let timer;
    button.addEventListener('click', async () => {
        clearTimeout(timer);
        button.classList.remove('copied');
        button.textContent = 'Kopyala';
        try {
            await navigator.clipboard.writeText(field.value);
            button.classList.add('copied');
            button.textContent = 'Kopyalandı';
            status.className = 'visually-hidden';
            status.textContent = field.id === 'token' ? 'Anahtar kopyalandı.' : 'Adres kopyalandı.';
            timer = setTimeout(() => {
                button.textContent = 'Kopyala';
                button.classList.remove('copied');
            }, 2000);
        } catch {
            field.focus();
            field.select();
            status.className = 'form-text text-danger';
            status.textContent = 'Kopyalama izni yok. Seçili metni elle kopyalayın.';
        }
    });
});

const confirmation = document.getElementById('confirmation');
if (confirmation) {
    $(document).on('submit', 'form[data-confirm]', function (e) {
        e.preventDefault();
        if (confirmation.open) return;

        const { confirm, detail, when, action } = this.dataset;
        document.getElementById('confirm-title').textContent = confirm;
        document.getElementById('confirm-detail').textContent = detail;
        document.getElementById('confirm-when').textContent = when;
        document.getElementById('confirm-action').textContent = action;
        confirmation.returnValue = '';
        confirmation.addEventListener('close', () => {
            if (confirmation.returnValue === 'accept') this.submit();
        }, { once: true });
        confirmation.showModal();
    });
    confirmation.addEventListener('click', e => {
        if (e.target === confirmation) confirmation.close('dismiss');
    });
}

// Randevu seçimlerini sayfadan ayrılmadan güncelle.
const steps = document.getElementById('booking-steps');
if (steps) {
    const status = document.getElementById('booking-status');
    const error = document.getElementById('booking-error');
    const notes = new Map();
    let pending;
    let pet = steps.querySelector('#petId')?.value;

    async function refresh() {
        const form = steps.querySelector('#booking-options');
        const url = new URL(form.action);
        url.search = new URLSearchParams(new FormData(form));
        const previousSlot = steps.querySelector('[name="StartTime"]:checked')?.value;
        const oldPost = steps.querySelector('form[method="post"]');
        if (oldPost) oldPost.inert = true;

        pending?.abort();
        const request = pending = new AbortController();
        steps.setAttribute('aria-busy', 'true');
        status.textContent = 'Seçenekler güncelleniyor…';
        error.hidden = true;
        try {
            const response = await fetch(url, {
                headers: { 'X-Requested-With': 'XMLHttpRequest' },
                signal: request.signal, cache: 'no-store'
            });
            if (response.redirected) {
                location.assign(response.url);
                return;
            }
            if (!response.ok) throw new Error(response.status);
            const page = new DOMParser().parseFromString(await response.text(), 'text/html');
            if (request.signal.aborted) return;
            const next = page.querySelector('#booking-options');
            if (!next) throw new Error('Missing booking options');

            const note = steps.querySelector('#OwnerNote');
            if (note) notes.set(pet, note.value);
            const sameBooking = pet === next.querySelector('#petId')?.value &&
                ['ServiceId', 'VeterinarianId'].every(key =>
                    oldPost?.elements[key].value === page.querySelector('form[method="post"]')?.elements[key].value);
            pet = next.querySelector('#petId')?.value;
            const nextNote = page.querySelector('#OwnerNote');
            if (nextNote) nextNote.value = notes.get(pet) || '';
            if (sameBooking && previousSlot) {
                const slot = page.querySelector('[name="StartTime"][value="' + previousSlot + '"]');
                if (slot) slot.checked = true;
            }

            const active = document.activeElement;
            const focusKey = active.id || active.dataset.date || active.value;
            const y = window.scrollY;
            steps.replaceChildren(...page.body.children);
            if (focusKey && form.contains(active)) {
                const target = Array.from(steps.querySelectorAll('select, input, a[data-date]'))
                    .find(el => (el.id || el.dataset.date || el.value) === focusKey && el.name === active.name);
                target?.focus({ preventScroll: true });
            }
            window.scrollTo({ top: y, behavior: 'instant' });
            history.replaceState(history.state, '', url);
            status.textContent = 'Seçenekler güncellendi.';
        } catch (err) {
            if (request.signal.aborted) return;
            status.textContent = '';
            error.hidden = false;
            form.after(error);
        } finally {
            if (pending === request) steps.removeAttribute('aria-busy');
        }
    }

    steps.addEventListener('change', e => {
        if (e.target.closest('#booking-options')) refresh();
    });
    steps.addEventListener('click', e => {
        const day = e.target.closest('a[data-date]');
        if (!day || e.ctrlKey || e.metaKey || e.shiftKey || e.altKey) return;
        e.preventDefault();
        steps.querySelector('#date').value = day.dataset.date;
        refresh();
    });
    steps.addEventListener('submit', e => {
        if (e.target.id === 'booking-options') {
            e.preventDefault();
            refresh();
        } else if (e.target.inert) e.preventDefault();
    });
    error.querySelector('button').addEventListener('click', refresh);
}
