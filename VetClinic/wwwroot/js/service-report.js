const form = document.getElementById('service-report');
const table = document.getElementById('report-table');
const message = document.getElementById('report-message');
const money = new Intl.NumberFormat('tr-TR', { minimumFractionDigits: 2, maximumFractionDigits: 2 });

async function loadReport() {
    const query = new URLSearchParams(new FormData(form));
    table.hidden = true;
    if (query.get('from') > query.get('to')) {
        message.textContent = 'Başlangıç tarihi bitişten sonra olamaz.';
        return;
    }
    message.textContent = 'Rapor yükleniyor…';
    const button = form.querySelector('button');
    button.disabled = true;
    try {
        const response = await fetch(form.action + '?' + query);
        if (response.status === 401) {
            message.textContent = 'Oturumunuz sona erdi. Yeniden giriş yapın.';
            return;
        }
        if (!response.ok) throw new Error(response.status);
        const rows = await response.json();
        const body = table.tBodies[0];
        body.replaceChildren();
        for (const item of rows) {
            const row = body.insertRow();
            row.insertCell().textContent = item.serviceName;
            for (const value of [item.total, item.completed, money.format(item.revenue) + ' ₺']) {
                const cell = row.insertCell();
                cell.className = 'text-end';
                cell.textContent = value;
            }
        }
        table.hidden = !rows.length;
        message.textContent = rows.length ? '' : 'Bu tarihler arasında randevu yok.';
    } catch {
        message.textContent = 'Rapor alınamadı. Lütfen yeniden deneyin.';
    } finally {
        button.disabled = false;
    }
}

form.addEventListener('submit', event => {
    event.preventDefault();
    loadReport();
});
loadReport();
