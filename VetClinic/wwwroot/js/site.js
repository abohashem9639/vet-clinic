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

// Geri alınamaz küçük işlemler (ör. aşı kaydı silme) için onay sorusu
$(document).on('submit', 'form[data-confirm]', function (e) {
    if (!window.confirm($(this).data('confirm'))) e.preventDefault();
});

// Randevu alma: seçim değişince sayfa bir sonraki adımla yenilenir (JS yoksa "Devam" düğmesi görünür)
$(document).on('change', 'form[data-autosubmit] select, form[data-autosubmit] input', function () {
    this.form.submit();
});
