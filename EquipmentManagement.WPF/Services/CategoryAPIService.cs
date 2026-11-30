using EquipmentManagement.WPF.Models;
using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text;

namespace EquipmentManagement.WPF.Services
{
    public class CategoryAPIService
    {
        private static readonly HttpClient _client = new HttpClient
        {
            BaseAddress = new Uri("https://localhost:7010")
        };

        public async Task<List<CategoryDTO>> GetAllCategories()
        {
            return await _client.GetFromJsonAsync<List<CategoryDTO>>("/api/Categories")?? new List<CategoryDTO>();
        }

        public async Task<CategoryDTO?> GetCategoryById(int id)
        {
            return await _client.GetFromJsonAsync<CategoryDTO>($"/api/Categories/{id}")??null;
        }
    }
}
