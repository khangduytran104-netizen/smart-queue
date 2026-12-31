using System;
using System.Collections.Generic;
using System.Linq;

enum DeskState { OPEN, PAUSED, CLOSED }

record Visit(string Ticket, string Desk, string Status, bool HasAppt,
             string CustomerName, string Phone, double WaitMin);

class QueueSystemDSA
{
    // --- CTDL DÙNG CHUNG GIỮA 102 VÀ QUẢN TRỊ/TV ---
    readonly Dictionary<string, (bool Active, HashSet<string> Scopes)> staffs = new(); // FR-26
    readonly Dictionary<string, DeskState> deskState = new();                          // FR-27 <-> FR-15
    readonly Dictionary<string, int> deskCap = new(), deskSeq = new();                 // BR-07 (FR-15)

    readonly Dictionary<string, LinkedList<string>> queues = new();                    // Hàng đợi FIFO
    readonly Dictionary<string, LinkedListNode<string>> nodes = new();                 // Xóa giữa O(1)
    readonly Dictionary<string, string> activeByCust = new();                          // 1 lượt/khách O(1)
    readonly Dictionary<string, Visit> visits = new();                                 // Tra cứu phiếu O(1)
    readonly List<string> auditLogs = new();                                           // Nhật ký (FR-29)

    // ===== PHẦN QUẢN TRỊ (FR-26, FR-27) =====
    public void SetStaff(string id, bool active, params string[] desks)
    {
        staffs[id] = (active, new HashSet<string>(desks));
        auditLogs.Add($"STAFF {id} active={active}");
    }

    public bool SetDesk(string staffId, string desk, DeskState state, int cap = 50)
    {
        // TC-16: khóa tài khoản hoặc sai scope -> chặn ngay
        if (!staffs.TryGetValue(staffId, out var s) || !s.Active || !s.Scopes.Contains(desk))
            return false;

        deskState[desk] = state;
        deskCap[desk] = cap;
        auditLogs.Add($"DESK {desk} -> {state} by {staffId}");
        return true;
    }

    // ===== PHẦN 102: LẤY SỐ - THEO DÕI - RỜI HÀNG ĐỢI (FR-15, FR-16, FR-17) =====
    public string TakeNumber(string custId, string name, string phone, string desk, bool hasAppt)
    {
        if (activeByCust.ContainsKey(custId)) return "ERR: ACTIVE_VISIT";
        if (deskState.GetValueOrDefault(desk, DeskState.CLOSED) != DeskState.OPEN)
            return "ERR: DESK_NOT_OPEN"; // Liên kết trực tiếp FR-27

        deskSeq.TryAdd(desk, 0);
        if (deskSeq[desk] >= deskCap.GetValueOrDefault(desk, 50)) return "ERR: NO_CAPACITY";

        queues.TryAdd(desk, new LinkedList<string>());
        string ticket = $"{desk}-{++deskSeq[desk]:D3}";

        nodes[ticket] = queues[desk].AddLast(ticket); // O(1)
        visits[ticket] = new Visit(ticket, desk, "WAITING", hasAppt, name, phone, WaitMin: 5);
        activeByCust[custId] = ticket;
        return $"OK: {ticket}";
    }

    public string Track(string custId) // FR-16: chỉ trả thông tin cá nhân + số người trước
    {
        if (!activeByCust.TryGetValue(custId, out var t)) return "NO_ACTIVE_VISIT";
        int ahead = 0;
        for (var cur = nodes[t].Previous; cur != null; cur = cur.Previous) ahead++;
        string serving = queues[visits[t].Desk].First?.Value ?? "NONE";
        return $"{t} | Serving={serving} | Ahead={ahead}";
    }

    public string LeaveQueue(string custId, bool confirmCancelAppt) // FR-17: xóa node O(1)
    {
        if (!activeByCust.TryGetValue(custId, out var t)) return "NOT_FOUND";
        var v = visits[t];
        if (v.Status != "WAITING") return "NOT_WAITING";
        if (v.HasAppt && !confirmCancelAppt) return "WARN: CONFIRM_CANCEL_APPT";

        queues[v.Desk].Remove(nodes[t]); // O(1)
        nodes.Remove(t);
        activeByCust.Remove(custId);
        visits[t] = v with { Status = v.HasAppt ? "LEFT_APPT_CANCELLED" : "LEFT" };
        return "LEFT_OK";
    }

    // ===== PHẦN TV & BÁO CÁO (FR-22, FR-28, FR-29) =====
    public List<string> GetTvDisplay(string desk) // FR-22 / TC-14: ẩn hoàn toàn tên & SĐT
        => visits.Values
                 .Where(v => v.Desk == desk && v.Status == "WAITING")
                 .Select(v => $"{v.Ticket} - {v.Desk} ({v.Status})")
                 .ToList();

    public string ExportCsv(string adminId, string desk) // FR-28, FR-29 / TC-15
    {
        var list = visits.Values.Where(v => v.Desk == desk).ToList();
        int total = list.Count;
        int left = list.Count(v => v.Status.StartsWith("LEFT"));
        double avgWait = total > 0 ? list.Average(v => v.WaitMin) : 0;

        auditLogs.Add($"EXPORT_CSV desk={desk} by {adminId}");
        return $"Desk,Total,Left,AvgWait\n{desk},{total},{left},{avgWait:F1}";
    }

    static void Main()
    {
        var sys = new QueueSystemDSA();

        // 1. Quản trị cấp quyền & mở quầy Q1 (FR-26, FR-27)
        sys.SetStaff("AD1", active: true, "Q1");
        sys.SetDesk("AD1", "Q1", DeskState.OPEN, cap: 2);

        // 2. Khách lấy số, theo dõi, rời hàng đợi (102: FR-15, 16, 17)
        Console.WriteLine(sys.TakeNumber("U1", "Nguyen A", "090111", "Q1", false));
        Console.WriteLine(sys.TakeNumber("U2", "Tran B", "090222", "Q1", true));
        Console.WriteLine("Track U2: " + sys.Track("U2"));
        Console.WriteLine("U2 leave (chưa xác nhận): " + sys.LeaveQueue("U2", false));
        Console.WriteLine("U2 leave (đồng ý): " + sys.LeaveQueue("U2", true));

        // 3. Quản trị tạm dừng Q1 -> Phần 102 bị chặn lấy số ngay lập tức
        sys.SetDesk("AD1", "Q1", DeskState.PAUSED, cap: 2);
        Console.WriteLine("U3 lấy số khi Q1 PAUSED: " + sys.TakeNumber("U3", "Le C", "090333", "Q1", false));

        // 4. Màn hình TV (không lộ PII) & Xuất CSV (FR-22, 28, 29)
        Console.WriteLine("\n--- TV ---");
        sys.GetTvDisplay("Q1").ForEach(Console.WriteLine);

        Console.WriteLine("\n--- CSV ---");
        Console.WriteLine(sys.ExportCsv("AD1", "Q1"));

        Console.WriteLine("\n--- AUDIT LOG ---");
        sys.auditLogs.ForEach(Console.WriteLine);
    }
}
