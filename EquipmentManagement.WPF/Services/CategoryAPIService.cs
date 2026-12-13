using EquipmentManagement.WPF.Models;

namespace EquipmentManagement.WPF.Services
{
    public class CategoryAPIService
    {
        public async Task<List<CategoryDTO>> GetAllCategories()
        {
            return await ApiClient.GetAsync<List<CategoryDTO>>("/api/Categories") ?? new List<CategoryDTO>();
        }

        public async Task<CategoryDTO?> GetCategoryById(int id)
        {
            return await ApiClient.GetAsync<CategoryDTO?>($"/api/Categories/{id}");
        }

        public async Task<CategoryDTO?> CreateCategory(CategoryCreateDTO dto)
        {
            return await ApiClient.PostAsync<CategoryCreateDTO, CategoryDTO>("/api/Categories", dto);
        }

        public async Task UpdateCategory(int id, CategoryCreateDTO dto)
        {
            await ApiClient.PutAsync($"/api/Categories/{id}", dto);
        }

        public async Task DeleteCategories(List<int> ids)
        {
            await ApiClient.DeleteIdsAsync("/api/Categories", ids);
        }
    }
}
