(function () {
    const canvas = document.getElementById('trend');
    const ctx = canvas.getContext('2d');
    const topicSelect = document.getElementById('trend-topic');
    const hoursSelect = document.getElementById('trend-hours');
    const info = document.getElementById('trend-info');

    const css = name => getComputedStyle(document.documentElement).getPropertyValue(name).trim();

    function fitCanvas() {
        const ratio = window.devicePixelRatio || 1;
        const width = canvas.clientWidth;
        const height = canvas.clientHeight;
        canvas.width = Math.round(width * ratio);
        canvas.height = Math.round(height * ratio);
        ctx.setTransform(ratio, 0, 0, ratio, 0, 0);
        return { width, height };
    }

    function draw(data) {
        const { width, height } = fitCanvas();
        const pad = { left: 56, right: 16, top: 16, bottom: 34 };
        const fg = css('--fg') || '#222';
        const muted = css('--muted') || '#888';

        ctx.clearRect(0, 0, width, height);
        ctx.font = '12px Segoe UI, Arial, sans-serif';
        ctx.fillStyle = muted;

        if (!data.points.length) {
            ctx.fillText('Немає даних за обраний період. Запустіть симулятор і зачекайте кілька секунд.', pad.left, height / 2);
            return;
        }

        const times = data.points.map(p => new Date(p.t).getTime());
        const values = data.points.map(p => p.v);
        let yMin = Math.min(...values);
        let yMax = Math.max(...values);
        if (data.min !== null && data.min !== undefined) yMin = Math.min(yMin, data.min);
        if (data.max !== null && data.max !== undefined) yMax = Math.max(yMax, data.max);
        if (yMin === yMax) { yMin -= 1; yMax += 1; }
        const span = yMax - yMin;
        yMin -= span * 0.05;
        yMax += span * 0.05;

        const xMin = Math.min(...times);
        const xMax = Math.max(...times) === xMin ? xMin + 1 : Math.max(...times);

        const x = t => pad.left + (t - xMin) / (xMax - xMin) * (width - pad.left - pad.right);
        const y = v => height - pad.bottom - (v - yMin) / (yMax - yMin) * (height - pad.top - pad.bottom);

        // Сітка та підписи осі Y
        ctx.strokeStyle = muted;
        ctx.globalAlpha = 0.25;
        ctx.lineWidth = 1;
        for (let i = 0; i <= 5; i++) {
            const value = yMin + (yMax - yMin) * i / 5;
            const py = y(value);
            ctx.beginPath(); ctx.moveTo(pad.left, py); ctx.lineTo(width - pad.right, py); ctx.stroke();
        }
        ctx.globalAlpha = 1;
        ctx.fillStyle = muted;
        for (let i = 0; i <= 5; i++) {
            const value = yMin + (yMax - yMin) * i / 5;
            ctx.fillText(value.toFixed(value >= 10 ? 0 : 1), 6, y(value) + 4);
        }

        // Підписи осі X (час)
        for (let i = 0; i <= 4; i++) {
            const t = xMin + (xMax - xMin) * i / 4;
            const label = new Date(t).toLocaleTimeString([], { hour: '2-digit', minute: '2-digit' });
            ctx.fillText(label, x(t) - 16, height - 12);
        }

        // Допустимі межі тривоги
        ctx.setLineDash([6, 4]);
        ctx.strokeStyle = '#c0392b';
        ctx.lineWidth = 1.5;
        [data.min, data.max].forEach(limit => {
            if (limit === null || limit === undefined || limit < yMin || limit > yMax) return;
            ctx.beginPath(); ctx.moveTo(pad.left, y(limit)); ctx.lineTo(width - pad.right, y(limit)); ctx.stroke();
        });
        ctx.setLineDash([]);

        // Лінія графіка
        ctx.strokeStyle = '#2e86de';
        ctx.lineWidth = 2;
        ctx.beginPath();
        data.points.forEach((p, i) => {
            const px = x(new Date(p.t).getTime());
            const py = y(p.v);
            if (i === 0) ctx.moveTo(px, py); else ctx.lineTo(px, py);
        });
        ctx.stroke();

        ctx.fillStyle = fg;
        ctx.fillText(`${data.name}${data.unit ? ', ' + data.unit : ''}`, pad.left, 12);
    }

    async function load() {
        const topic = encodeURIComponent(topicSelect.value);
        try {
            const res = await fetch(`/Trends/Data?topic=${topic}&hours=${hoursSelect.value}`, { cache: 'no-store' });
            if (res.redirected) { window.location.reload(); return; }
            if (!res.ok) throw new Error(`HTTP ${res.status}`);
            const data = await res.json();
            info.textContent = `Точок: ${data.points.length}`;
            draw(data);
        } catch (e) {
            info.textContent = 'Помилка завантаження даних';
            console.error(e);
        }
    }

    topicSelect.addEventListener('change', load);
    hoursSelect.addEventListener('change', load);
    window.addEventListener('resize', load);
    load();
    setInterval(load, 10000);
})();
