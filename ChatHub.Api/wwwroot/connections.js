
(() => {
    const fieldLabels = {
        BotToken: "Bot token",
        WebhookSecret: "Webhook secret (opcionalno, generiše se sam)",
        AccessToken: "Access token",
        PhoneNumberId: "Phone Number ID",
        VerifyToken: "Verify token (isti kao u Meta dashboardu)",
        ApiVersion: "API verzija (opcionalno, npr. v27.0)",
        PageAccessToken: "Page access token",
        PageId: "Page ID",
        AccountId: "Instagram account ID",
        AuthToken: "Auth token",
        BotName: "Ime bota (opcionalno)"
    };

    const sourceLabels = {
        database: "Povezano (baza)",
        config: "Povezano (User Secrets)",
        none: "Nije povezano"
    };

    const hints = {
        Telegram: "Webhook se registruje automatski pri čuvanju.",
        WhatsApp: "U Meta dashboardu unesi Webhook URL i isti Verify token.",
        Messenger: "U Meta dashboardu unesi Webhook URL i isti Verify token.",
        Instagram: "U Meta dashboardu unesi Webhook URL i isti Verify token.",
        Viber: "Webhook za Viber se postavlja preko set_webhook poziva."
    };

    const flash = {};

    const overlay = document.createElement("div");
    overlay.className = "conn-overlay hidden";
    overlay.innerHTML = `
        <div class="conn-panel">
            <div class="conn-header">
                <h2>Poveži kanale</h2>
                <button type="button" class="conn-close" aria-label="Zatvori">×</button>
            </div>
            <div class="conn-list"></div>
        </div>`;
    document.body.append(overlay);

    const list = overlay.querySelector(".conn-list");

    function open() {
        overlay.classList.remove("hidden");
        loadConnections();
    }

    function close() {
        overlay.classList.add("hidden");
    }

    document.getElementById("connections-btn").addEventListener("click", open);
    overlay.querySelector(".conn-close").addEventListener("click", close);

    overlay.addEventListener("click", (event) => {
        if (event.target === overlay) close();
    });

    document.addEventListener("keydown", (event) => {
        if (event.key === "Escape") close();
    });

    async function loadConnections() {
        list.textContent = "Učitavanje...";

        try {
            const response = await fetch("/api/connections");

            if (response.status === 403) {
                list.textContent = "Kanali se mogu podešavati samo s računara na kom radi aplikacija.";
                return;
            }
            if (!response.ok) {
                list.textContent = `Greška pri učitavanju (${response.status}).`;
                return;
            }

            const connections = await response.json();

            list.innerHTML = "";
            for (const conn of connections) {
                list.append(renderCard(conn));
            }
        } catch {
            list.textContent = "Server nije dostupan.";
        }
    }

    function renderCard(conn) {
        const card = document.createElement("div");
        card.className = "conn-card";

        const head = document.createElement("div");
        head.className = "conn-card-head";

        const badge = document.createElement("span");
        badge.className = `badge ch-${conn.channelType}`;
        badge.textContent = conn.name;

        const status = document.createElement("span");
        status.className = `conn-status conn-${conn.source}`;
        status.textContent = sourceLabels[conn.source] ?? conn.source;

        head.append(badge, status);
        card.append(head);

        if (hints[conn.name]) {
            const hint = document.createElement("p");
            hint.className = "conn-hint";
            hint.textContent = hints[conn.name];
            card.append(hint);
        }

        if (conn.webhookUrl) {
            const row = document.createElement("div");
            row.className = "conn-webhook";

            const code = document.createElement("code");
            code.textContent = conn.webhookUrl;

            const copy = document.createElement("button");
            copy.type = "button";
            copy.className = "conn-small";
            copy.textContent = "Kopiraj";
            copy.addEventListener("click", async () => {
                await navigator.clipboard.writeText(conn.webhookUrl);
                copy.textContent = "Kopirano ✓";
                setTimeout(() => (copy.textContent = "Kopiraj"), 1500);
            });

            row.append(code, copy);
            card.append(row);
        }

        const form = document.createElement("form");
        form.className = "conn-form";
        form.autocomplete = "off";

        for (const field of conn.fields) {
            const label = document.createElement("label");

            const caption = document.createElement("span");
            caption.textContent = (fieldLabels[field.key] ?? field.key) + (field.required ? " *" : "");

            const input = document.createElement("input");
            input.name = field.key;
            input.type = field.secret ? "password" : "text";
            input.autocomplete = field.secret ? "new-password" : "off";
            input.placeholder = conn.source === "database"
                ? "ostavi prazno = bez promjene"
                : "";

            label.append(caption, input);
            form.append(label);
        }

        const actions = document.createElement("div");
        actions.className = "conn-actions";

        const save = document.createElement("button");
        save.type = "submit";
        save.textContent = "Sačuvaj";
        actions.append(save);

        if (conn.source === "database") {
            const remove = document.createElement("button");
            remove.type = "button";
            remove.className = "conn-danger";
            remove.textContent = "Ukloni iz baze";
            remove.addEventListener("click", () => removeConnection(conn));
            actions.append(remove);
        }

        form.append(actions);

        const message = document.createElement("div");
        message.className = "conn-message";
        if (flash[conn.channelType]) {
            message.textContent = flash[conn.channelType].text;
            message.classList.add(flash[conn.channelType].type);
            delete flash[conn.channelType];
        }
        form.append(message);

        form.addEventListener("submit", (event) => {
            event.preventDefault();
            saveConnection(conn, form, save, message);
        });

        card.append(form);
        return card;
    }


    async function saveConnection(conn, form, saveButton, message) {
       
        const values = {};
        for (const input of form.querySelectorAll("input")) {
            const value = input.value.trim();
            if (value) values[input.name] = value;
        }

        saveButton.disabled = true;
        message.className = "conn-message";
        message.textContent = "Čuvam...";

        try {
            const response = await fetch(`/api/connections/${conn.name}`, {
                method: "PUT",
                headers: { "Content-Type": "application/json" },
                body: JSON.stringify(values)
            });

            if (!response.ok) {
                message.textContent = await response.text();
                message.classList.add("error");
                return;
            }

            const result = await response.json();
            flash[conn.channelType] = result.warning
                ? { text: result.warning, type: "warning" }
                : { text: "Sačuvano ✓", type: "success" };

            await loadConnections(); 
        } catch {
            message.textContent = "Server nije dostupan.";
            message.classList.add("error");
        } finally {
            saveButton.disabled = false;
        }
    }

    async function removeConnection(conn) {
        if (!confirm(`Ukloniti ${conn.name} iz baze? Kanal će ponovo koristiti User Secrets (ako postoje).`)) {
            return;
        }

        const response = await fetch(`/api/connections/${conn.name}`, { method: "DELETE" });

        flash[conn.channelType] = response.ok
            ? { text: "Uklonjeno iz baze.", type: "success" }
            : { text: `Greška (${response.status}).`, type: "error" };

        await loadConnections();
    }
})();