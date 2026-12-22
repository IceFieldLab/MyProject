// Форма «Новий запис»: свій вид робіт, швидкі дедлайни, перевірка фото й вікно «Перевірте дані».
(function () {
    'use strict';

    var MAX_PHOTOS = 2;

    var form = document.getElementById('create-form');
    if (!form) { return; }

    var workChoice = document.getElementById('work-choice');
    var customWrap = document.getElementById('custom-work-wrap');
    var customInput = document.getElementById('custom-work');
    var deadline = document.getElementById('deadline');
    var photos = document.getElementById('photos');
    var photoError = document.getElementById('photo-error');
    var dialog = document.getElementById('confirm-dialog');
    var summary = document.getElementById('confirm-summary');
    var openBtn = document.getElementById('open-confirm');
    var backBtn = document.getElementById('confirm-back');
    var okBtn = document.getElementById('confirm-ok');

    // 1. Пункт «Свій варіант…» показує додаткове поле.
    function syncCustomWork() {
        var isCustom = workChoice.value === '__custom';
        customWrap.hidden = !isCustom;
        customInput.required = isCustom;
    }
    workChoice.addEventListener('change', syncCustomWork);
    syncCustomWork();

    // 2. Кнопки швидкого вибору дедлайну.
    function toIsoDate(date) {
        var month = String(date.getMonth() + 1).padStart(2, '0');
        var day = String(date.getDate()).padStart(2, '0');
        return date.getFullYear() + '-' + month + '-' + day;
    }
    var chips = form.querySelectorAll('.chip[data-days]');
    chips.forEach(function (chip) {
        chip.addEventListener('click', function () {
            var date = new Date();
            date.setDate(date.getDate() + Number(chip.getAttribute('data-days')));
            deadline.value = toIsoDate(date);
        });
    });

    // 3. Не більше двох фото.
    function photosAreValid() {
        if (photos.files.length > MAX_PHOTOS) {
            photos.value = '';
            photoError.textContent = 'Можна додати не більше ' + MAX_PHOTOS + ' фото. Оберіть файли ще раз.';
            return false;
        }
        photoError.textContent = '';
        return true;
    }
    photos.addEventListener('change', photosAreValid);

    // 4. Вікно «Перевірте дані» перед збереженням.
    function value(id) {
        var el = document.getElementById(id);
        return el ? el.value.trim() : '';
    }

    function selectedText(select) {
        var option = select.options[select.selectedIndex];
        return option ? option.text : '';
    }

    function addRow(label, text) {
        var dt = document.createElement('dt');
        dt.textContent = label;
        var dd = document.createElement('dd');
        dd.textContent = text || '—';
        summary.appendChild(dt);
        summary.appendChild(dd);
    }

    function formatDate(iso) {
        var parts = iso.split('-');
        return parts.length === 3 ? parts[2] + '.' + parts[1] + '.' + parts[0] : iso;
    }

    openBtn.addEventListener('click', function () {
        if (!form.reportValidity()) { return; }
        if (!photosAreValid()) { return; }

        while (summary.firstChild) { summary.removeChild(summary.firstChild); }

        var work = workChoice.value === '__custom' ? value('custom-work') : selectedText(workChoice);

        addRow('Телефон', value('phone'));
        addRow('Ім\'я клієнта', value('client-name'));
        addRow('Telegram / Viber', value('messenger'));
        addRow('Пристрій', value('device-model') + ' (' + selectedText(document.getElementById('device-type')) + ')');
        addRow('Комплектація і стан', value('accessories'));
        addRow('Вид робіт', work);
        addRow('Опис', value('description'));
        addRow('Дедлайн', formatDate(deadline.value));
        addRow('Фото', photos.files.length > 0 ? String(photos.files.length) : 'без фото');

        dialog.showModal();
    });

    backBtn.addEventListener('click', function () { dialog.close(); });

    okBtn.addEventListener('click', function () {
        // Захист від подвійного натискання: інакше створяться два записи.
        okBtn.disabled = true;
        backBtn.disabled = true;
        form.submit();
    });
})();
