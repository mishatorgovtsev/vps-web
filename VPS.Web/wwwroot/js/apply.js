(function () {
    var type = document.getElementById('ApplicantType');
    var contactField = document.getElementById('contact-person-field');
    var nameLabel = document.getElementById('name-label');
    var phone = document.getElementById('Phone');

    // Для юрлица показываем «Контактное лицо» и меняем подпись у имени
    function updateApplicantType() {
        var isLegal = type.value === type.dataset.legal;
        contactField.hidden = !isLegal;
        nameLabel.textContent = isLegal ? 'Название организации' : 'ФИО';
    }

    // Маска телефона: +7 (900) 555-01-01
    function formatPhone(value) {
        var d = value.replace(/\D/g, '');
        if (d.length && (d[0] === '7' || d[0] === '8')) d = d.slice(1);
        d = d.slice(0, 10);
        if (!d.length) return '';

        var out = '+7 (' + d.slice(0, 3);
        if (d.length >= 3) out += ')';
        if (d.length > 3) out += ' ' + d.slice(3, 6);
        if (d.length > 6) out += '-' + d.slice(6, 8);
        if (d.length > 8) out += '-' + d.slice(8, 10);
        return out;
    }

    type.addEventListener('change', updateApplicantType);
    updateApplicantType();

    phone.addEventListener('input', function (e) {
        // При стирании не переформатируем, иначе скобку и дефис не удалить
        if (e.inputType && e.inputType.indexOf('delete') === 0) return;
        phone.value = formatPhone(phone.value);
    });
})();