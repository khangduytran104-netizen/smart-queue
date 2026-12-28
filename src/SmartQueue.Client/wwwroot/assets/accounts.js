const $ = id => document.getElementById(id);
const errors = {
    INVALID_ACCOUNT: 'Kiểm tra họ tên, email và mật khẩu.',
    EMAIL_USED: 'Email đã được sử dụng.',
    ACTIVE_VISIT: 'Không thể bỏ dịch vụ đang có lượt.',
    SHIFT_OVERLAP: 'Nhân viên hoặc quầy đã có ca trùng giờ.',
    INVALID_SHIFT: 'Kiểm tra quầy, ngày làm, giờ ca và khoảng nghỉ.',
    SHIFT_IN_USE: 'Ca đã có lịch hoặc phiếu. Hãy giữ nguyên phân công và thời gian phục vụ.',
    DAY_OFF: 'Nhân viên nghỉ trong ngày này.',
    REMOVE_SHIFTS_FIRST: 'Cần xử lý các ca làm trước khi đặt ngày nghỉ.',
    INVALID_SERVICE: 'Kiểm tra tên, số phút và giá dịch vụ.',
    NO_CURRENT_SHIFT: 'Quầy chưa có ca đang diễn ra.'
};
function notify(text, error = false) {
    const el = $('notice');
    el.hidden = false;
    el.className = error ? 'error' : '';
    el.textContent = text;
}
async function api(path, method = 'GET', data) {
    const headers = {};
    if (method !== 'GET') {
        headers['X-CSRF-Token'] = (await api('auth/csrf')).token;
        headers['Content-Type'] = 'application/json';
    }
    const response = await fetch('/api/v1/' + path, { method, headers, body: JSON.stringify(data) });
    const value = await response.json().catch(() => null);
    if (response.status === 401 && path !== 'auth/login') {
        location.assign('/Auth');
        throw Error('Phiên đã hết hạn.');
    }
    if (!response.ok) throw Error(errors[value] || (response.status === 401
        ? 'Email hoặc mật khẩu không đúng.' : 'Không thể thực hiện. Hãy kiểm tra dữ liệu và quyền truy cập.'));
    return value;
}
function action(fn) {
    return async event => {
        event?.preventDefault();
        const control = event?.submitter || event?.currentTarget;
        if (control) control.disabled = true;
        try { await fn(); }
        catch (error) { notify(error.message, true); }
        finally { if (control) control.disabled = false; }
    };
}
for (const name of ['login','register']) {
    const form = $(name);
    if (form) form.onsubmit = action(async () => {
        const values = Object.fromEntries(new FormData(form));
        const result = await api('auth/' + name, 'POST', values);
        form.reset();
        if (name === 'login') location.assign(result.page);
        else {
            $('login').elements.email.value = values.email;
            $('login').elements.password.focus();
            notify('Đã tạo tài khoản. Bạn có thể đăng nhập.');
        }
    });
}
if ($('logout')) {
    $('logout').onclick = action(async () => { await api('auth/logout','POST'); location.assign('/Auth'); });
    let last = Date.now();
    for (const type of ['pointerdown','keydown']) document.addEventListener(type, event => {
        if (event.isTrusted && Date.now() - last > 60000) {
            last = Date.now();
            api('auth/activity','POST').catch(e => notify(e.message,true));
        }
    });
}

function add(parent, tag, text = '') {
    const el = document.createElement(tag);
    el.textContent = text;
    parent.append(el);
    return el;
}
function button(parent, text, fn) {
    const b = add(parent, 'button', text);
    b.type = 'button';
    b.onclick = action(fn);
}
let tab = 'services';
const items = {};
const lookup = (key,id) => items[key]?.find(x => x.id === id);
const staff = id => lookup('staff',id)?.fullName || id;
const desk = id => lookup('desks',id)?.deskName || id;
const status = row => row.accepting ? 'Đang nhận khách' : 'Đã ngừng nhận';
const summaries = {
    services: r => [r.serviceName, r.durationMinutes + ' phút · ' + r.price.toLocaleString('vi-VN') + ' đ · ' + status(r)],
    staff: r => [r.fullName, r.email + ' · ' + (r.enabled ? status(r) : 'Cần đặt mật khẩu')],
    desks: r => [r.deskName, r.id],
    shifts: r => [staff(r.staffId) + ' · ' + desk(r.deskId), r.workDate + ' · ' + r.starts + ' – ' + r.ends],
    'days-off': r => [staff(r.staffId), r.workDate]
};
function toggle(parent, shift) {
    const paused = shift.shiftStatus === 'PAUSED';
    button(parent, paused ? 'Mở lại quầy' : 'Tạm dừng', async () => {
        await api('desks/' + shift.deskId + '/status','PATCH',{ status: paused ? 'OPEN' : 'PAUSED' });
        await refresh();
    });
}
async function refresh() {
    const current = await api('desks');
    if ($('current')) {
        $('current').replaceChildren();
        if (!current.length) add($('current'),'p','Chưa có ca làm vào lúc này.');
        for (const shift of current) {
            const card = add($('current'),'article');
            add(card,'h2','Quầy ' + shift.deskId);
            add(card,'p',shift.starts + ' – ' + shift.ends);
            toggle(card,shift);
        }
        return;
    }
    await Promise.all(Object.keys(summaries).map(async key => items[key] = await api('admin/' + key)));
    items.current = current;
    render();
}
function render() {
    for (const b of document.querySelectorAll('[data-tab]')) b.setAttribute('aria-pressed',b.dataset.tab === tab);
    const list = $('records');
    list.replaceChildren();
    if (!items[tab].length) add(list,'p','Chưa có dữ liệu.');
    for (const row of items[tab]) {
        const card = add(list,'article');
        const [title,detail] = summaries[tab](row);
        add(card,'strong',title);
        add(card,'p',detail);
        if (tab !== 'days-off') button(card,'Sửa',() => edit(row));
        if (tab === 'desks') {
            const shift = items.current.find(s => s.deskId === row.id);
            if (shift) toggle(card,shift);
        }
        if (tab === 'shifts' || tab === 'days-off') button(card,'Xóa',async () => {
            if (!confirm('Xóa mục này?')) return;
            await api('admin/' + tab + '/' + (row.id || row.staffId + '/' + row.workDate),'DELETE');
            await refresh();
        });
    }
    edit();
}
function edit(row = {}) {
    const form = $('editor');
    const key = tab;
    form.replaceChildren();
    add(form,'h2',row.id ? 'Chỉnh sửa' : 'Thêm mới');
    function field(label, name, type='text', value=row[name], required=true) {
        const wrap = add(form,'label',label);
        const input = add(wrap,'input');
        input.type = type;
        input.name = name;
        input.required = required;
        input.value = value ?? '';
        if (type === 'number') input.min = name === 'price' ? 0 : 1;
        if (type === 'password') input.autocomplete = 'new-password';
        return input;
    }
    function check(label,name,checked,value) {
        const input = field(label,name,'checkbox',value,false);
        input.checked = checked;
        input.parentNode.prepend(input);
    }
    function select(label,name,options,title) {
        const input = add(add(form,'label',label),'select');
        input.required = true;
        input.name = name;
        for (const option of options) add(input,'option',title(option.id)).value = option.id;
        if (row[name]) input.value = row[name];
    }
    if (key === 'services') {
        field('Tên dịch vụ','name','text',row.serviceName);
        field('Thời lượng (phút)','durationMinutes','number').max = 1440;
        field('Giá (đồng)','price','number');
    } else if (key === 'staff') {
        field('Họ tên','fullName');
        field('Email','email','email');
        field(row.enabled ? 'Mật khẩu mới (tùy chọn)' : 'Mật khẩu','password','password','',!row.enabled);
        add(form,'p','Dịch vụ phụ trách');
        for (const service of items.services)
            check(service.serviceName,'serviceIds',row.serviceIds?.includes(service.id),service.id);
        add(form,'p','Gán quầy theo từng ca trong mục Ca làm.');
    } else if (key === 'desks') field('Tên quầy','name','text',row.deskName);
    else {
        select('Nhân viên','staffId',items.staff,staff);
        field('Ngày','workDate','date');
        if (key === 'shifts') {
            select('Quầy','deskId',items.desks,desk);
            field('Bắt đầu','starts','time');
            field('Kết thúc','ends','time');
            field('Nghỉ từ','breakStart','time',row.breakStart,false);
            field('Nghỉ đến','breakEnd','time',row.breakEnd,false);
        }
    }
    if (['staff','services'].includes(key)) check('Nhận lượt mới','accepting',row.accepting ?? true,'yes');
    add(form,'button','Lưu');
    if (row.id) button(form,'Hủy sửa',() => edit());
    form.onsubmit = action(async () => {
        const fields = new FormData(form);
        const data = Object.fromEntries(fields);
        if (['staff','services'].includes(key)) data.accepting = fields.has('accepting');
        if (key === 'staff') {
            data.serviceIds = fields.getAll('serviceIds');
            if (!data.password) delete data.password;
        }
        if (key === 'services') {
            data.price = Number(data.price);
            data.durationMinutes = Number(data.durationMinutes);
        }
        if (key === 'shifts') {
            data.breakStart ||= null;
            data.breakEnd ||= null;
        }
        const id = key === 'days-off' ? data.staffId + '/' + data.workDate : row.id;
        await api('admin/' + key + (id ? '/' + id : ''),id ? 'PUT' : 'POST',data);
        await refresh();
        notify('Đã lưu thay đổi.');
    });
}
if ($('management') || $('current')) {
    await action(refresh)();
    for (const b of document.querySelectorAll('[data-tab]')) b.onclick = () => { tab = b.dataset.tab; render(); };
}
