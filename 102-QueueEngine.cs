using System;
using System.Collections.Generic;

enum Status { WAITING, SERVING, LEFT, LEFT_APPT_CANCELLED }
enum ErrCode { NONE, DESK_CLOSED, ON_BREAK, ACTIVE_VISIT, NO_CAPACITY, NOT_FOUND, NOT_WAITING, NEED_APPT_CONFIRM }

record Ticket(string Code, string Desk, Status State, bool HasAppt);

class QueueEngine
{
    readonly Dictionary<string, LinkedList<string>> queues = new();
    readonly Dictionary<string, LinkedListNode<string>> nodes = new();
    readonly Dictionary<string, Ticket> tickets = new();
    readonly Dictionary<string, string> activeByCustomer = new(); // 1 lượt hoạt động / khách
    readonly Dictionary<string, (bool Open, bool OnBreak, int CapBR07)> desks = new();
    readonly Dictionary<string, int> seq = new();

    public void ConfigDesk(string desk, bool open, bool onBreak, int capBR07)
        => desks[desk] = (open, onBreak, capBR07);

    // FR-15: kiểm tra quầy mở, ca/giờ nghỉ, 1 lượt hoạt động, BR-07 -> cấp số hoặc NO_CAPACITY
    public (Ticket? ticket, ErrCode err) TakeNumber(string customerId, string desk, bool hasAppt)
    {
        if (activeByCustomer.ContainsKey(customerId)) return (null, ErrCode.ACTIVE_VISIT);
        if (!desks.TryGetValue(desk, out var d) || !d.Open) return (null, ErrCode.DESK_CLOSED);
        if (d.OnBreak) return (null, ErrCode.ON_BREAK);

        seq.TryAdd(desk, 0);
        if (seq[desk] >= d.CapBR07) return (null, ErrCode.NO_CAPACITY);

        queues.TryAdd(desk, new LinkedList<string>());
        string code = $"{desk}-{++seq[desk]:D3}"; // vd: NV01-001
        var node = queues[desk].AddLast(code);
        var ticket = new Ticket(code, desk, Status.WAITING, hasAppt);

        nodes[code] = node;
        tickets[code] = ticket;
        activeByCustomer[customerId] = code;
        return (ticket, ErrCode.NONE);
    }

    // FR-16: chỉ trả thông tin của chính khách + số đang gọi + số người chờ trước (không lộ khách khác)
    public (string Code, Status State, string Serving, int Ahead)? Track(string customerId)
    {
        if (!activeByCustomer.TryGetValue(customerId, out var code)) return null;
        var t = tickets[code];
        var list = queues[t.Desk];
        var node = nodes[code];

        int ahead = 0;
        for (var cur = node.Previous; cur != null; cur = cur.Previous) ahead++;

        string serving = list.First?.Value ?? "NONE";
        return (t.Code, t.State, serving, ahead);
    }

    // FR-17: chỉ hủy WAITING; có lịch hẹn thì cảnh báo & chỉ hủy lịch khi khách đồng ý
    public (bool ok, ErrCode err, string? warning) LeaveQueue(string customerId, bool confirmCancelAppt)
    {
        if (!activeByCustomer.TryGetValue(customerId, out var code))
            return (false, ErrCode.NOT_FOUND, null);

        var t = tickets[code];
        if (t.State != Status.WAITING) return (false, ErrCode.NOT_WAITING, null);

        if (t.HasAppt && !confirmCancelAppt)
            return (false, ErrCode.NEED_APPT_CONFIRM, "Phiếu gắn lịch hẹn: xác nhận hủy lịch mới rời hàng đợi.");

        queues[t.Desk].Remove(nodes[code]);
        nodes.Remove(code);
        activeByCustomer.Remove(customerId);

        var nextState = t.HasAppt ? Status.LEFT_APPT_CANCELLED : Status.LEFT;
        tickets[code] = t with { State = nextState };
        return (true, ErrCode.NONE, null);
    }

    static void Main()
    {
        var q = new QueueEngine();
        q.ConfigDesk("NV01", open: true, onBreak: false, capBR07: 2);

        // TC-08: cấp số + trùng lượt + hết hạn mức BR-07
        Console.WriteLine(q.TakeNumber("KH1", "NV01", hasAppt: false));
        Console.WriteLine(q.TakeNumber("KH2", "NV01", hasAppt: true));
        Console.WriteLine(q.TakeNumber("KH3", "NV01", hasAppt: false)); // NO_CAPACITY
        Console.WriteLine(q.TakeNumber("KH1", "NV01", hasAppt: false)); // ACTIVE_VISIT

        // FR-16: theo dõi lượt
        Console.WriteLine(q.Track("KH2"));

        // TC-10 / FR-17: cảnh báo lịch hẹn -> từ chối -> đồng ý hủy
        Console.WriteLine(q.LeaveQueue("KH2", confirmCancelAppt: false));
        Console.WriteLine(q.LeaveQueue("KH2", confirmCancelAppt: true));
        Console.WriteLine(q.Track("KH1"));

        // TC-23: quầy nghỉ / đóng
        q.ConfigDesk("NV02", open: true, onBreak: true, capBR07: 5);
        Console.WriteLine(q.TakeNumber("KH3", "NV02", hasAppt: false)); // ON_BREAK
    }
}
