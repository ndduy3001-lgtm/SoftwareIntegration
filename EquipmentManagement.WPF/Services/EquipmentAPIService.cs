using EquipmentManagement.WPF.Models;

namespace EquipmentManagement.WPF.Services
{
    public class EquipmentAPIService
    {
        public async Task<List<EquipmentDTO>> GetAllEquipment()
        {
            return await ApiClient.GetAsync<List<EquipmentDTO>>("/api/Equipment") ?? new List<EquipmentDTO>();
        }

        public async Task<EquipmentDTO?> GetEquipmentById(int id)
        {
            return await ApiClient.GetAsync<EquipmentDTO?>($"/api/Equipment/{id}");
        }

        public async Task<EquipmentDTO?> CreateEquipment(EquipmentCreateDTO dto)
        {
            return await ApiClient.PostAsync<EquipmentCreateDTO, EquipmentDTO>("/api/Equipment", dto);
        }

        public async Task UpdateEquipment(int id, EquipmentCreateDTO dto)
        {
            await ApiClient.PutAsync($"/api/Equipment/{id}", dto);
        }

        public async Task DeleteEquipment(List<int> ids)
        {
            await ApiClient.DeleteIdsAsync("/api/Equipment", ids);
        }
    }
}
