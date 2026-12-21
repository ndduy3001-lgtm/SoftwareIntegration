using EquipmentManagement.API;
using EquipmentManagement.API.Models;

namespace EquipmentManagement.Tests.Infrastructure;

/// <summary>
/// Quy tắc "quá hạn" dùng làm chuẩn đối chiếu (test oracle) trong bộ test trả thiết bị.
/// Backend API hiện KHÔNG có endpoint tính quá hạn; quy tắc này nằm ở WPF
/// (DashboardView.xaml.cs: expected.Date &lt; DateTime.Today với chi tiết chưa trả).
/// Lớp này mô phỏng đúng Business Rule trong đặc tả:
/// "Phiếu mượn quá hạn nếu đã qua ngày trả dự kiến và còn ít nhất một thiết bị chưa trả."
/// </summary>
public static class OverdueRule
{
    /// <summary>Phiếu quá hạn: ngày trả dự kiến &lt; hôm nay VÀ còn ít nhất một chi tiết chưa trả.</summary>
    public static bool IsRecordOverdue(BorrowRecord record, IEnumerable<BorrowDetail> detailsOfRecord, DateTime today)
        => record.ExpectedReturnDate.Date < today.Date
           && detailsOfRecord.Any(d => d.ActualReturnDate == null);

    /// <summary>Số thiết bị quá hạn theo cách Dashboard WPF đếm (mỗi chi tiết chưa trả của phiếu đã qua hạn tính 1).</summary>
    public static int CountOverdueItems(IEnumerable<BorrowRecord> records, IEnumerable<BorrowDetail> details, DateTime today)
    {
        var recordMap = records.ToDictionary(r => r.BorrowRecordId);
        return details.Count(d =>
            d.ActualReturnDate == null
            && recordMap.TryGetValue(d.BorrowRecordId, out var r)
            && r.ExpectedReturnDate.Date < today.Date);
    }
}

/// <summary>
/// Đối chiếu tính nhất quán giữa BorrowDetails (chi tiết chưa trả) và Equipment.Status.
/// Dùng cho INT-05 / INT-08 và Business Rule cuối ("mượn/trả phải nhất quán").
/// </summary>
public static class ReturnConsistency
{
    public static IReadOnlyList<string> FindViolations(EquipmentDbContext db)
    {
        var violations = new List<string>();
        var equipments = db.Equipment.ToList();
        var activeByEquipment = db.BorrowDetails
            .Where(d => d.ActualReturnDate == null)
            .GroupBy(d => d.EquipmentId)
            .ToDictionary(g => g.Key, g => g.Count());

        foreach (var eq in equipments)
        {
            activeByEquipment.TryGetValue(eq.EquipmentId, out var active);

            if (active > 1)
                violations.Add($"{eq.EquipmentCode}: có {active} chi tiết mượn chưa trả.");
            if (active >= 1 && eq.Status != "Borrowed")
                violations.Add($"{eq.EquipmentCode}: còn chi tiết chưa trả nhưng Status = {eq.Status}.");
            if (active == 0 && eq.Status == "Borrowed")
                violations.Add($"{eq.EquipmentCode}: Status = Borrowed nhưng không có chi tiết chưa trả.");
        }

        return violations;
    }
}
