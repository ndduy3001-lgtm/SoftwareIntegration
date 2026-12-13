using EquipmentManagement.WPF.Models;

namespace EquipmentManagement.WPF.Services
{
    public class BorrowRecordAPIService
    {
        public async Task<List<BorrowRecordDTO>> GetAllBorrowRecords()
        {
            return await ApiClient.GetAsync<List<BorrowRecordDTO>>("/api/BorrowRecords") ?? new List<BorrowRecordDTO>();
        }

        public async Task<BorrowRecordDTO?> GetBorrowRecordById(int id)
        {
            return await ApiClient.GetAsync<BorrowRecordDTO?>($"/api/BorrowRecords/{id}");
        }

        public async Task<BorrowRecordDTO?> CreateBorrowRecord(BorrowRecordCreateDTO dto)
        {
            return await ApiClient.PostAsync<BorrowRecordCreateDTO, BorrowRecordDTO>("/api/BorrowRecords", dto);
        }

        public async Task UpdateBorrowRecord(int id, BorrowRecordCreateDTO dto)
        {
            await ApiClient.PutAsync($"/api/BorrowRecords/{id}", dto);
        }

        public async Task DeleteBorrowRecords(List<int> ids)
        {
            await ApiClient.DeleteIdsAsync("/api/BorrowRecords", ids);
        }
    }
}

