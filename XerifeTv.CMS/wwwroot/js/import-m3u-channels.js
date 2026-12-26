// Lê a lista M3U: devolve os canais e quantas entradas foram ignoradas
function parseM3uChannels(text) {
    const channels = [];
    let ignoredVod = 0;
    let withoutName = 0;
    let info = null;

    for (const rawLine of text.replace(/^\uFEFF/, '').split(/\r?\n/)) {
        const line = rawLine.trim();

        if (/^#EXTINF:/i.test(line)) {
            info = parseExtInf(line);
            continue;
        }
        if (!line || line.startsWith('#')) continue;

        const isHttpUrl = /^https?:\/\/\S+$/i.test(line);
        if (isHttpUrl && isVodUrl(line)) ignoredVod++;
        else if (!isHttpUrl || !info?.title) withoutName++;
        else channels.push({ ...info, url: line });

        info = null;
    }

    return { channels, ignoredVod, withoutName };
}

function parseExtInf(line) {
    const attributes = {};
    // Tira os atributos antes, porque o valor entre aspas pode ter vírgula
    const rest = line.replace(/([\w-]+)="([^"]*)"/g, (_, name, value) => {
        attributes[name.toLowerCase()] = value.trim();
        return '';
    });

    return {
        title: rest.slice(rest.indexOf(',') + 1).trim(),
        logo: attributes['tvg-logo'] || '',
        category: (attributes['group-title'] || '').split('⫸').pop().trim() || 'Geral'
    };
}

function isVodUrl(url) {
    return /\/(movie|series)\//i.test(url) || /\.(mp4|mkv|avi|mov|webm)(\?|$)/i.test(url);
}

// Marca cada canal como novo, já cadastrado ou repetido dentro da própria lista
function classifyM3uChannels(channels, existingChannels) {
    const normalize = value => (value || '').trim().toLowerCase();
    const existingTitles = new Set(existingChannels.map(c => normalize(c.title)));
    const existingUrls = new Set(existingChannels.map(c => (c.url || '').trim()).filter(Boolean));
    const seenTitles = new Set();
    const seenUrls = new Set();

    return channels.map((channel, id) => {
        const title = normalize(channel.title);
        let status = 'new';
        if (existingTitles.has(title) || existingUrls.has(channel.url)) status = 'existing';
        else if (seenTitles.has(title) || seenUrls.has(channel.url)) status = 'repeated';

        seenTitles.add(title);
        seenUrls.add(channel.url);
        return { ...channel, id, status, logoStatus: channel.logo ? 'checking' : 'broken' };
    });
}

function initM3uImport() {
    const PAGE_SIZE = 50;
    const LOGO_CONCURRENCY = 10;
    const LOGO_TIMEOUT_MS = 10000;
    const STATUS_BADGES = {
        new: ['Novo', 'text-bg-success'],
        existing: ['Já cadastrado', 'text-bg-secondary'],
        repeated: ['Repetido na lista', 'text-bg-secondary']
    };
    const LOGO_BADGES = {
        ok: ['Logo ok', 'text-bg-success'],
        broken: ['Logo com problema', 'text-bg-warning'],
        checking: ['Testando logo...', 'text-bg-light']
    };

    const byId = id => document.getElementById(id);
    const modal = byId('importFromM3uModal');
    if (!modal) return;

    const fileInput = byId('m3uFile');
    const searchInput = byId('m3uSearch');
    const groupSelect = byId('m3uGroup');
    const statusSelect = byId('m3uStatus');
    const selectAll = byId('m3uSelectAll');
    const submitButton = byId('m3uSubmit');

    let channels = [];
    let selectedIds = new Set();
    let renderedRows = new Map();
    let summaryNotes = '';
    let page = 1;
    // Muda a cada arquivo/fechamento: interrompe o teste de logos anterior
    let generation = 0;
    let hasImported = false;
    let isSubmitting = false;

    function showMessage(text, type = 'danger') {
        const message = byId('m3uMessage');
        message.className = `alert alert-${type} mt-3 mb-0${text ? '' : ' d-none'}`;
        message.textContent = text;
    }

    function reset() {
        generation++;
        channels = [];
        selectedIds = new Set();
        page = 1;
        searchInput.value = '';
        statusSelect.value = '';
        byId('m3uPreview').classList.add('d-none');
        showMessage('');
        renderSelection();
    }

    function getFilteredChannels() {
        const search = searchInput.value.trim().toLowerCase();
        const status = statusSelect.value;

        return channels.filter(c =>
            (!search || c.title.toLowerCase().includes(search))
            && (!groupSelect.value || c.category === groupSelect.value)
            && (!status || c.status === status || `logo-${c.logoStatus}` === status));
    }

    function createBadge([text, className]) {
        const badge = document.createElement('span');
        badge.className = `badge ${className} me-1`;
        badge.textContent = text;
        return badge;
    }

    // Atualiza só a logo e o selo da linha, sem recriar a lista
    function updateRowLogo(channel) {
        const rendered = renderedRows.get(channel.id);
        if (!rendered || rendered.logoStatus === channel.logoStatus) return;

        const [text, className] = LOGO_BADGES[channel.logoStatus];
        rendered.logoStatus = channel.logoStatus;
        rendered.logoBadge.className = `badge ${className} me-1`;
        rendered.logoBadge.textContent = text;
        rendered.logo.style.visibility = channel.logoStatus === 'ok' ? 'visible' : 'hidden';
        if (channel.logoStatus === 'ok') rendered.logo.src = channel.logo;
    }

    function createRow(channel) {
        const row = document.createElement('tr');

        const checkbox = document.createElement('input');
        checkbox.type = 'checkbox';
        checkbox.className = 'form-check-input';
        checkbox.checked = selectedIds.has(channel.id);
        checkbox.disabled = channel.status !== 'new';
        checkbox.setAttribute('aria-label', `Selecionar ${channel.title}`);
        checkbox.addEventListener('change', () => {
            if (checkbox.checked) selectedIds.add(channel.id);
            else selectedIds.delete(channel.id);
            renderSelection();
        });

        const logo = document.createElement('img');
        logo.alt = '';
        logo.style.cssText = 'width: 56px; height: 32px; object-fit: contain;';
        const logoBadge = createBadge(LOGO_BADGES[channel.logoStatus]);
        renderedRows.set(channel.id, { logo, logoBadge, logoStatus: null });
        updateRowLogo(channel);

        const contents = [
            [checkbox],
            [logo],
            [channel.title],
            [channel.category],
            [createBadge(STATUS_BADGES[channel.status]), logoBadge]
        ];
        contents.forEach(content => {
            const cell = document.createElement('td');
            cell.append(...content);
            row.append(cell);
        });
        return row;
    }

    function renderSelection() {
        const count = selectedIds.size;
        const selectable = getFilteredChannels().filter(c => c.status === 'new');
        const selectedInFilter = selectable.filter(c => selectedIds.has(c.id)).length;

        byId('m3uSelectedCount').textContent = count
            ? `${count} ${count === 1 ? 'canal selecionado' : 'canais selecionados'}`
            : 'Nenhum canal selecionado';
        submitButton.disabled = isSubmitting || count === 0;
        selectAll.disabled = selectable.length === 0;
        selectAll.checked = selectable.length > 0 && selectedInFilter === selectable.length;
        selectAll.indeterminate = selectedInFilter > 0 && selectedInFilter < selectable.length;
    }

    function renderSummary() {
        const count = predicate => channels.filter(predicate).length;
        const checking = count(c => c.logoStatus === 'checking');

        byId('m3uSummary').textContent = [
            `${channels.length} canais na lista`,
            `${count(c => c.status === 'new')} novos`,
            `${count(c => c.status === 'existing')} já cadastrados`,
            `${count(c => c.logoStatus === 'broken')} com problema na logo`,
            checking ? `testando ${checking} logos...` : '',
            summaryNotes
        ].filter(Boolean).join(' · ');
    }

    function render() {
        const filtered = getFilteredChannels();
        const totalPages = Math.max(1, Math.ceil(filtered.length / PAGE_SIZE));
        page = Math.min(page, totalPages);
        renderedRows = new Map();

        const rows = filtered.slice((page - 1) * PAGE_SIZE, page * PAGE_SIZE).map(createRow);
        if (rows.length === 0) {
            const row = document.createElement('tr');
            const cell = document.createElement('td');
            cell.colSpan = 5;
            cell.className = 'text-center py-4';
            cell.textContent = 'Nenhum canal encontrado com esse filtro.';
            row.append(cell);
            rows.push(row);
        }

        byId('m3uRows').replaceChildren(...rows);
        byId('m3uPage').textContent = `Página ${page} de ${totalPages}`;
        byId('m3uPrev').disabled = page <= 1;
        byId('m3uNext').disabled = page >= totalPages;
        renderSummary();
        renderSelection();
    }

    function renderGroups() {
        const groups = [...new Set(channels.map(c => c.category))].sort((a, b) => a.localeCompare(b, 'pt-BR'));
        groupSelect.replaceChildren(
            new Option('Todas as categorias', ''),
            ...groups.map(group => new Option(group, group)));
    }

    function testLogo(url) {
        return new Promise(resolve => {
            const image = new Image();
            const finish = isOk => {
                clearTimeout(timer);
                image.onload = image.onerror = null;
                resolve(isOk);
            };
            const timer = setTimeout(() => finish(false), LOGO_TIMEOUT_MS);
            image.onload = () => finish(true);
            image.onerror = () => finish(false);
            image.src = url;
        });
    }

    async function testLogos() {
        const currentGeneration = generation;
        // Logo repetida entre canais é testada uma vez só
        const pendingUrls = [...new Set(channels.map(c => c.logo).filter(Boolean))];

        async function runWorker() {
            while (pendingUrls.length > 0 && currentGeneration === generation) {
                const url = pendingUrls.shift();
                const logoStatus = await testLogo(url) ? 'ok' : 'broken';
                if (currentGeneration !== generation) return;
                channels = channels.map(c => c.logo === url ? { ...c, logoStatus } : c);
            }
        }

        const refreshTimer = setInterval(() => {
            if (currentGeneration === generation) refreshLogos();
        }, 1000);
        await Promise.all(Array.from({ length: LOGO_CONCURRENCY }, runWorker));
        clearInterval(refreshTimer);
        if (currentGeneration === generation) refreshLogos();
    }

    function refreshLogos() {
        channels.forEach(updateRowLogo);
        renderSummary();
    }

    async function loadFile(file) {
        reset();
        const currentGeneration = generation;
        showMessage('Lendo a lista...', 'info');

        try {
            const result = parseM3uChannels(await file.text());
            if (result.channels.length === 0) {
                showMessage('Nenhum canal encontrado. Cada link precisa ter uma linha #EXTINF com o nome logo acima.');
                return;
            }

            const { data: existingChannels } = await axios.get('/Channels/Existing');
            if (currentGeneration !== generation) return;

            channels = classifyM3uChannels(result.channels, existingChannels);
            summaryNotes = [
                result.ignoredVod ? `${result.ignoredVod} filmes/séries ignorados` : '',
                result.withoutName ? `${result.withoutName} links sem nome ou inválidos ignorados` : ''
            ].filter(Boolean).join(' · ');

            showMessage('');
            byId('m3uPreview').classList.remove('d-none');
            renderGroups();
            render();
            testLogos();
        } catch (error) {
            console.error('Erro ao ler a lista M3U:', error);
            if (currentGeneration === generation) showMessage('Não foi possível ler a lista. Tente novamente.');
        }
    }

    async function submit() {
        const selected = channels.filter(c => selectedIds.has(c.id));
        isSubmitting = true;
        submitButton.disabled = true;
        submitButton.textContent = 'Cadastrando...';

        try {
            const { data } = await axios.post('/Channels/Import', {
                channels: selected.map(c => ({
                    title: c.title,
                    categories: c.category,
                    logoUrl: c.logo,
                    videoUrl: c.url,
                    videoStreamFormat: 'hls',
                    followRedirect: true
                }))
            });

            hasImported = hasImported || data.createdCount > 0;
            channels = channels.map(c => selectedIds.has(c.id) ? { ...c, status: 'existing' } : c);
            selectedIds = new Set();
            render();
            showMessage(
                `${data.createdCount} canais cadastrados.${data.skippedCount ? ` ${data.skippedCount} pulados por já existirem.` : ''}`,
                'success');
        } catch (error) {
            console.error('Erro ao cadastrar canais:', error);
            showMessage('Não foi possível cadastrar os canais. Tente novamente.');
        } finally {
            isSubmitting = false;
            submitButton.textContent = 'Cadastrar selecionados';
            renderSelection();
        }
    }

    const applyFilter = () => { page = 1; render(); };

    fileInput.addEventListener('change', () => fileInput.files[0] ? loadFile(fileInput.files[0]) : reset());
    searchInput.addEventListener('input', applyFilter);
    groupSelect.addEventListener('change', applyFilter);
    statusSelect.addEventListener('change', applyFilter);
    byId('m3uPrev').addEventListener('click', () => { page--; render(); });
    byId('m3uNext').addEventListener('click', () => { page++; render(); });
    selectAll.addEventListener('change', () => {
        getFilteredChannels()
            .filter(c => c.status === 'new')
            .forEach(c => selectAll.checked ? selectedIds.add(c.id) : selectedIds.delete(c.id));
        render();
    });
    submitButton.addEventListener('click', submit);
    modal.addEventListener('hidden.bs.modal', () => {
        if (hasImported) {
            location.href = '/Channels';
            return;
        }
        fileInput.value = '';
        reset();
    });
}

if (typeof document !== 'undefined') initM3uImport();
if (typeof module !== 'undefined') module.exports = { parseM3uChannels, classifyM3uChannels };
