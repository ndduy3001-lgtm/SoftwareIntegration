using EquipmentManagement.WPF.Models;

namespace EquipmentManagement.WPF.Services
{
    public class BorrowDetailAPIService
    {
        public async Task<List<BorrowDetailDTO>> GetAllBorrowDetails()
        {
            return await ApiClient.GetAsync<List<BorrowDetailDTO>>("/api/BorrowDetail") ?? new List<BorrowDetailDTO>();
        }

        public async Task<BorrowDetailDTO?> GetBorrowDetailById(int id)
        {
            return await ApiClient.GetAsync<BorrowDetailDTO?>($"/api/BorrowDetail/{id}");
        }

        public async Task<BorrowDetailDTO?> CreateBorrowDetail(BorrowDetailCreateDTO dto)
        {
            return await ApiClient.PostAsync<BorrowDetailCreateDTO, BorrowDetailDTO>("/api/BorrowDetail", dto);
        }

        public async Task UpdateBorrowDetail(int id, BorrowDetailCreateDTO dto)
        {
            await ApiClient.PutAsync($"/api/BorrowDetail/{id}", dto);
        }

        public async Task DeleteBorrowDetails(List<int> ids)
        {
            await ApiClient.DeleteIdsAsync("/api/BorrowDetail", ids);
        }
    }
}

