using EquipmentManagement.WPF.Models;

namespace EquipmentManagement.WPF.Services
{
    public class BorrowerAPIService
    {
        public async Task<List<BorrowerDTO>> GetAllBorrowers()
        {
            return await ApiClient.GetAsync<List<BorrowerDTO>>("/api/Borrower") ?? new List<BorrowerDTO>();
        }

        public async Task<BorrowerDTO?> GetBorrowerById(int id)
        {
            return await ApiClient.GetAsync<BorrowerDTO?>($"/api/Borrower/{id}");
        }

        public async Task<BorrowerDTO?> CreateBorrower(BorrowerCreateDTO dto)
        {
            return await ApiClient.PostAsync<BorrowerCreateDTO, BorrowerDTO>("/api/Borrower", dto);
        }

        public async Task UpdateBorrower(int id, BorrowerCreateDTO dto)
        {
            await ApiClient.PutAsync($"/api/Borrower/{id}", dto);
        }

        public async Task DeleteBorrowers(List<int> ids)
        {
            await ApiClient.DeleteIdsAsync("/api/Borrower", ids);
        }
    }
}

