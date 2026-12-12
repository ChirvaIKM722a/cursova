(function () {
    const TOPIC_LIGHT  = 'lighting/1/sensors/room1/light';
    const TOPIC_MOTION = 'lighting/1/sensors/room1/motion';
    const TOPIC_LIGHTING = 'lighting/1/actuators/lighting/state';
    const TOPIC_DIMMER = 'lighting/1/actuators/dimmer/state';
    const STALE_AFTER_MS = 6000;   // дані старші за 6 с вважаються застарілими
    const POLL_MS = 1000;

    const $ = id => document.getElementById(id);

    // Останній відомий стан механізмів (за топіком), оновлюється з /Home/Actuators
    const actuatorStates = {};

    function setIndicator(id, reading) {
        const el = $(id);
        el.classList.remove('live', 'stale');
        if (!reading) return;
        const age = Date.now() - new Date(reading.receivedAtUtc).getTime();
        el.classList.add(age > STALE_AFTER_MS ? 'stale' : 'live');
    }

    function render(data) {
        const badge = $('mqtt-status');
        badge.textContent = data.connected ? "MQTT: підключено" : "MQTT: немає з'єднання";
        badge.className = 'badge ' + (data.connected ? 'on' : 'off');

        const byTopic = {};
        data.sensors.forEach(s => byTopic[s.topic] = s);
        const light = byTopic[TOPIC_LIGHT];
        const motion = byTopic[TOPIC_MOTION];

        if (light) {
            $('light-value').textContent = light.value.toFixed(1);
            $('light-unit').textContent = 'лк';
        }
        setIndicator('ind-light', light);
        if (light) {
            const el = $('ind-light');
            el.classList.toggle('alarm', light.value > Number(el.dataset.max));
        }

        if (motion) {
            $('motion-value').textContent = motion.value >= 1 ? 'Рух виявлено' : 'Руху немає';
            $('pir-dot').style.fill = motion.value >= 1 ? 'var(--ok)' : 'var(--off)';
        }
        setIndicator('ind-motion', motion);

        renderLamp();

        const times = data.sensors.map(s => new Date(s.receivedAtUtc).getTime());
        $('last-update').textContent = times.length
            ? 'Оновлено: ' + new Date(Math.max(...times)).toLocaleTimeString()
            : 'Оновлено: —';
    }

    // Світильник на схемі відображає справжній стан механізмів, а не розрахунок у браузері
    function renderLamp() {
        const lampOn = !!(actuatorStates[TOPIC_LIGHTING] && actuatorStates[TOPIC_LIGHTING].isOn);
        const dimmerOn = !!(actuatorStates[TOPIC_DIMMER] && actuatorStates[TOPIC_DIMMER].isOn);
        const brightness = lampOn ? (dimmerOn ? 1 : 0.5) : 0;
        $('lamp').style.fill = lampOn ? 'var(--lamp)' : '';
        $('lamp-glow').setAttribute('opacity', (brightness * 0.6).toFixed(2));
        $('lamp-state').textContent = lampOn
            ? 'увімкнено, ' + Math.round(brightness * 100) + '%'
            : 'вимкнено';
    }

    function showActuator(a) {
        actuatorStates[a.topic] = a;
        document.querySelectorAll(`.actuator[data-topic="${a.topic}"]`).forEach(el => {
            el.classList.toggle('on', a.isOn);
            el.classList.toggle('off', !a.isOn);
            el.querySelector('.act-state').textContent = a.isOn ? 'УВІМК' : 'ВИМК';
            el.querySelector('.act-time').textContent = new Date(a.changedAtUtc).toLocaleTimeString();
            el.querySelector('title').textContent = a.reason;
        });
    }

    async function refreshActuators() {
        try {
            const res = await fetch('/Home/Actuators', { cache: 'no-store' });

            if (res.redirected) {   // сеанс завершено: сервер перенаправив на Login
                window.location.reload();
                return;
            }

            if (!res.ok) {
                throw new Error(`HTTP ${res.status}`);
            }

            const list = await res.json();
            list.forEach(showActuator);
            renderLamp();
        } catch (e) {
            console.error('Помилка оновлення механізмів', e);
        }
    }

    async function poll() {
        try {
            const response = await fetch('/Home/GetSensors', { cache: 'no-store' });
            if (response.redirected) {   // сеанс завершено: сервер перенаправив на Login
                window.location.reload();
                return;
            }
            if (response.ok) render(await response.json());
        } catch (e) {
            const badge = $('mqtt-status');
            badge.textContent = 'Сервер недоступний';
            badge.className = 'badge off';
        }
    }

    poll();
    refreshActuators();
    setInterval(poll, POLL_MS);
    setInterval(refreshActuators, POLL_MS);
})();
