$(function () {
    const form = $('#appointment-form');
    const vets = $('#veterinarian');
    const times = $('#appointment-time');
    const date = $('#appointment-date');
    let matches = [];
    let request;

    function showTimes(selectedTime) {
        const vet = matches.find(item => item.id === Number(vets.val()));
        const slots = vet ? vet.availableSlots : [];
        times.empty().append(new Option(slots.length ? 'Saat seçiniz' : 'Uygun saat yok', ''));
        slots.forEach(slot => times.append(new Option(slot, slot)));
        if (selectedTime) times.val(selectedTime);
    }

    function refresh(selectedVet, selectedTime) {
        if (request) request.abort();
        matches = [];
        vets.empty().append(new Option('Veteriner seçiniz', ''));
        showTimes();
        const data = { serviceId: $('#service').val(), date: date.val() };
        if (!data.serviceId || !data.date) return;
        if (form.data('appointment-id')) data.appointmentId = form.data('appointment-id');
        request = $.getJSON(form.data('availability-url'), data).done(response => {
            matches = response.veterinarians;
            matches.forEach(vet => vets.append(new Option(vet.name, vet.id)));
            if (selectedVet) vets.val(selectedVet);
            showTimes(selectedTime);
        }).fail((xhr, status) => {
            if (status !== 'abort') times.empty().append(new Option('Saatler yüklenemedi', ''));
        });
    }

    $('#service, #appointment-date').on('change', () => refresh());
    vets.on('change', () => showTimes());
    form.on('submit', function (event) {
        if (!times.val() || !vets.val() || !date.val()) {
            event.preventDefault();
            this.reportValidity();
            return;
        }
        $('#start-datetime').val(date.val() + 'T' + times.val());
    });
    refresh(form.data('selected-vet'), form.data('selected-time'));
});
