using well_fresh_pharma.Models;
using Microsoft.EntityFrameworkCore;

namespace well_fresh_pharma.Data
{
    public static class DbSeeder
    {
        public sealed record SeedDefaultProductsResult(int Added, int UpdatedImages);

        // The old placeholder that looked like an icon; keep for backfill replacement.
        private const string OldPlaceholderImageUrl = "/images/medicines/3af972ab-42f9-4488-b161-93415a966aa4.png";

        // Use the existing photo-like assets in wwwroot/images/medicines for seeded medicines.
        private static readonly string[] SeedImageUrls =
        {
            "/images/medicines/3781c5bd-2e20-42a0-9d02-9a2f654e50d4.jpg",
            "/images/medicines/4bc25e9b-5f26-4e4d-8970-12d7d8f2161e.jpg",
            "/images/medicines/c734fad8-8156-4b6b-9426-c2b219d011a5.jpg",
            "/images/medicines/dfc107f0-c808-4018-9ac1-884d3571f6f8.jpg",
            "/images/medicines/faab6d28-f765-42cc-8d65-59fb4c702406.webp",
        };

        private static readonly Dictionary<string, string> SeedCategoryImageUrls = new(StringComparer.OrdinalIgnoreCase)
        {
            ["Allergy"] = "/images/medicines/dfc107f0-c808-4018-9ac1-884d3571f6f8.jpg",
            ["Pain Relief"] = "/images/medicines/4bc25e9b-5f26-4e4d-8970-12d7d8f2161e.jpg",
            ["Cardiovascular"] = "/images/medicines/3781c5bd-2e20-42a0-9d02-9a2f654e50d4.jpg",
            ["Gastrointestinal"] = "/images/medicines/c734fad8-8156-4b6b-9426-c2b219d011a5.jpg",
            ["Antibiotics"] = "/images/medicines/faab6d28-f765-42cc-8d65-59fb4c702406.webp",
            ["Respiratory"] = "/images/medicines/dfc107f0-c808-4018-9ac1-884d3571f6f8.jpg",
            ["Diabetes"] = "/images/medicines/4bc25e9b-5f26-4e4d-8970-12d7d8f2161e.jpg",
            ["Hypertension"] = "/images/medicines/3781c5bd-2e20-42a0-9d02-9a2f654e50d4.jpg",
            ["Vitamins"] = "/images/medicines/c734fad8-8156-4b6b-9426-c2b219d011a5.jpg",
            ["Dermatology"] = "/images/medicines/faab6d28-f765-42cc-8d65-59fb4c702406.webp",
        };

        private static string PickSeedImageUrl(Product p)
        {
            if (!string.IsNullOrWhiteSpace(p.Category) && SeedCategoryImageUrls.TryGetValue(p.Category, out var url))
            {
                return url;
            }

            if (SeedImageUrls.Length == 0)
            {
                return OldPlaceholderImageUrl;
            }

            var key = string.IsNullOrWhiteSpace(p.Name) ? p.Category : p.Name;
            var hash = StableHashFNV1a32(key);
            var index = (int)(hash % (uint)SeedImageUrls.Length);
            return SeedImageUrls[index];
        }

        private static bool IsSeedPlaceholderImage(string? imageUrl)
        {
            if (string.IsNullOrWhiteSpace(imageUrl)) return true;
            if (string.Equals(imageUrl, OldPlaceholderImageUrl, StringComparison.OrdinalIgnoreCase)) return true;

            for (var i = 0; i < SeedImageUrls.Length; i++)
            {
                if (string.Equals(imageUrl, SeedImageUrls[i], StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        private static uint StableHashFNV1a32(string? value)
        {
            const uint offset = 2166136261;
            const uint prime = 16777619;

            if (string.IsNullOrEmpty(value))
            {
                return offset;
            }

            uint hash = offset;
            for (var i = 0; i < value.Length; i++)
            {
                hash ^= value[i];
                hash *= prime;
            }
            return hash;
        }

        public static async Task SeedAsync(AppDbContext context, bool resetAdminCredentials = false)
        {
            await context.Database.EnsureCreatedAsync();

            var adminEmail = "admin@gmail.com";
            var admin = await context.Users.FirstOrDefaultAsync(u => u.Email == adminEmail);

            if (admin == null)
            {
                context.Users.Add(new User
                {
                    Username = "admin",
                    Email = adminEmail,
                    FullName = "System Admin",
                    PhoneNumber = "01750607080",
                    PasswordHash = BCrypt.Net.BCrypt.HashPassword("Admin@1234"),
                    UserRole = "Admin",
                    CreatedDate = DateTime.Now,
                    LastLogin = DateTime.Now,
                    IsActive = true
                });
            }
            else if (resetAdminCredentials)
            {
                admin.Username = string.IsNullOrWhiteSpace(admin.Username) ? "admin" : admin.Username;
                admin.FullName = string.IsNullOrWhiteSpace(admin.FullName) ? "System Admin" : admin.FullName;
                admin.PhoneNumber ??= "01750607080";
                admin.UserRole = "Admin";
                admin.IsActive = true;
                admin.PasswordHash = BCrypt.Net.BCrypt.HashPassword("Admin@1234");
                admin.LastLogin = DateTime.Now;
            }

            await SeedDefaultProductsAsync(context);
        }

        public static async Task<SeedDefaultProductsResult> SeedDefaultProductsAsync(AppDbContext context)
        {
            var now = DateTime.Now;

            var defaults = GetDefaultProducts(now);

            var defaultNames = defaults.Select(d => d.Name).ToList();
            var existingDefaults = await context.Products
                .Where(p => defaultNames.Contains(p.Name))
                .ToListAsync();

            var existingByName = new HashSet<string>(
                existingDefaults.Select(p => p.Name).Where(n => !string.IsNullOrWhiteSpace(n)),
                StringComparer.OrdinalIgnoreCase);

            var toAdd = defaults.Where(p => !existingByName.Contains(p.Name)).ToList();

            var defaultsByName = defaults
                .Where(d => !string.IsNullOrWhiteSpace(d.Name))
                .ToDictionary(d => d.Name, StringComparer.OrdinalIgnoreCase);

            var updatedImages = 0;
            foreach (var existing in existingDefaults)
            {
                if (defaultsByName.TryGetValue(existing.Name, out var d) && !string.IsNullOrWhiteSpace(d.ImageUrl))
                {
                    var shouldReplace = IsSeedPlaceholderImage(existing.ImageUrl);
                    if (shouldReplace && !string.Equals(existing.ImageUrl, d.ImageUrl, StringComparison.OrdinalIgnoreCase))
                    {
                        existing.ImageUrl = d.ImageUrl;
                        existing.LastUpdated = now;
                        updatedImages++;
                    }
                }
                else
                {
                    // If the product still uses one of our seed placeholders, clear it so the UI can fall back
                    // to a deterministic per-medicine generated image (avoids mismatched photos).
                    var shouldClear = IsSeedPlaceholderImage(existing.ImageUrl);
                    if (shouldClear && !string.IsNullOrWhiteSpace(existing.ImageUrl))
                    {
                        existing.ImageUrl = null;
                        existing.LastUpdated = now;
                        updatedImages++;
                    }
                }
            }

            // Also clear seed placeholders for any other products that might have been created earlier
            // (e.g., manual items that accidentally re-used a seed photo).
            var allSeedPlaceholderUrls = SeedImageUrls
                .Append(OldPlaceholderImageUrl)
                .ToArray();

            var otherPlaceholderProducts = await context.Products
                .Where(p => p.ImageUrl != null && allSeedPlaceholderUrls.Contains(p.ImageUrl))
                .ToListAsync();

            foreach (var p in otherPlaceholderProducts)
            {
                p.ImageUrl = null;
                p.LastUpdated = now;
            }

            if (otherPlaceholderProducts.Count > 0)
            {
                updatedImages += otherPlaceholderProducts.Count;
            }

            if (toAdd.Count == 0 && updatedImages == 0)
            {
                // Still persist any pending changes (e.g., admin user).
                await context.SaveChangesAsync();
                return new SeedDefaultProductsResult(0, 0);
            }

            if (toAdd.Count > 0)
            {
                context.Products.AddRange(toAdd);
            }

            await context.SaveChangesAsync();
            return new SeedDefaultProductsResult(toAdd.Count, updatedImages);
        }

        private static List<Product> GetDefaultProducts(DateTime now)
        {
            const string m = "Well Fresh Pharma";

            return new List<Product>
            {
                new() { Name = "Paracetamol 500mg", GenericName = "Acetaminophen", Description = "Relieves fever and mild-to-moderate pain.", Category = "Pain Relief", UnitPrice = 2.50m, PacketPrice = 25.00m, UnitsPerPacket = 10, Manufacturer = m, StockQuantity = 500, CreatedDate = now, LastUpdated = now },
                new() { Name = "Ibuprofen 400mg", GenericName = "Ibuprofen", Description = "Pain relief and anti-inflammatory (NSAID).", Category = "Pain Relief", UnitPrice = 4.00m, PacketPrice = 40.00m, UnitsPerPacket = 10, Manufacturer = m, StockQuantity = 350, CreatedDate = now, LastUpdated = now },
                new() { Name = "Aspirin 75mg", GenericName = "Acetylsalicylic Acid", Description = "Low-dose antiplatelet therapy as advised by a physician.", Category = "Cardiovascular", UnitPrice = 2.80m, PacketPrice = 28.00m, UnitsPerPacket = 10, Manufacturer = m, StockQuantity = 300, CreatedDate = now, LastUpdated = now },
                new() { Name = "Cetirizine 10mg", GenericName = "Cetirizine", Description = "Allergy relief for sneezing, runny nose, and itching.", Category = "Allergy", UnitPrice = 3.00m, PacketPrice = 30.00m, UnitsPerPacket = 10, Manufacturer = m, StockQuantity = 240, CreatedDate = now, LastUpdated = now },
                new() { Name = "Loratadine 10mg", GenericName = "Loratadine", Description = "Non-drowsy allergy relief.", Category = "Allergy", UnitPrice = 4.00m, PacketPrice = 40.00m, UnitsPerPacket = 10, Manufacturer = m, StockQuantity = 220, CreatedDate = now, LastUpdated = now },
                new() { Name = "Omeprazole 20mg", GenericName = "Omeprazole", Description = "Reduces stomach acid; used for GERD and ulcers.", Category = "Gastrointestinal", UnitPrice = 6.00m, PacketPrice = 60.00m, UnitsPerPacket = 10, Manufacturer = m, StockQuantity = 200, CreatedDate = now, LastUpdated = now },
                new() { Name = "Esomeprazole 20mg", GenericName = "Esomeprazole", Description = "Acid suppression for heartburn and reflux.", Category = "Gastrointestinal", UnitPrice = 7.00m, PacketPrice = 70.00m, UnitsPerPacket = 10, Manufacturer = m, StockQuantity = 180, CreatedDate = now, LastUpdated = now },
                new() { Name = "Famotidine 20mg", GenericName = "Famotidine", Description = "Relieves heartburn by reducing stomach acid.", Category = "Gastrointestinal", UnitPrice = 5.00m, PacketPrice = 50.00m, UnitsPerPacket = 10, Manufacturer = m, StockQuantity = 160, CreatedDate = now, LastUpdated = now },
                new() { Name = "Oral Rehydration Salts", GenericName = "ORS", Description = "Electrolyte replacement for dehydration due to diarrhea/vomiting.", Category = "Gastrointestinal", UnitPrice = 15.00m, PacketPrice = 15.00m, UnitsPerPacket = 1, Manufacturer = m, StockQuantity = 400, CreatedDate = now, LastUpdated = now },
                new() { Name = "Amoxicillin 500mg", GenericName = "Amoxicillin", Description = "Antibiotic for bacterial infections (use as prescribed).", Category = "Antibiotics", UnitPrice = 8.00m, PacketPrice = 80.00m, UnitsPerPacket = 10, Manufacturer = m, StockQuantity = 160, CreatedDate = now, LastUpdated = now },
                new() { Name = "Azithromycin 500mg", GenericName = "Azithromycin", Description = "Macrolide antibiotic for bacterial infections (use as prescribed).", Category = "Antibiotics", UnitPrice = 25.00m, PacketPrice = 75.00m, UnitsPerPacket = 3, Manufacturer = m, StockQuantity = 120, CreatedDate = now, LastUpdated = now },
                new() { Name = "Ciprofloxacin 500mg", GenericName = "Ciprofloxacin", Description = "Antibiotic for certain bacterial infections (use as prescribed).", Category = "Antibiotics", UnitPrice = 12.00m, PacketPrice = 120.00m, UnitsPerPacket = 10, Manufacturer = m, StockQuantity = 110, CreatedDate = now, LastUpdated = now },
                new() { Name = "Metronidazole 400mg", GenericName = "Metronidazole", Description = "Antibiotic/antiprotozoal for specific infections (use as prescribed).", Category = "Antibiotics", UnitPrice = 6.00m, PacketPrice = 60.00m, UnitsPerPacket = 10, Manufacturer = m, StockQuantity = 140, CreatedDate = now, LastUpdated = now },
                new() { Name = "Doxycycline 100mg", GenericName = "Doxycycline", Description = "Tetracycline antibiotic (use as prescribed).", Category = "Antibiotics", UnitPrice = 10.00m, PacketPrice = 100.00m, UnitsPerPacket = 10, Manufacturer = m, StockQuantity = 90, CreatedDate = now, LastUpdated = now },
                new() { Name = "Salbutamol Inhaler", GenericName = "Salbutamol", Description = "Relief of bronchospasm in asthma/COPD.", Category = "Respiratory", UnitPrice = 260.00m, PacketPrice = 260.00m, UnitsPerPacket = 1, Manufacturer = m, StockQuantity = 60, CreatedDate = now, LastUpdated = now },
                new() { Name = "Montelukast 10mg", GenericName = "Montelukast", Description = "Helps prevent asthma symptoms and allergic rhinitis.", Category = "Respiratory", UnitPrice = 12.00m, PacketPrice = 120.00m, UnitsPerPacket = 10, Manufacturer = m, StockQuantity = 120, CreatedDate = now, LastUpdated = now },
                new() { Name = "Dextromethorphan Syrup", GenericName = "Dextromethorphan", Description = "Cough suppressant for dry cough.", Category = "Respiratory", UnitPrice = 80.00m, PacketPrice = 80.00m, UnitsPerPacket = 1, Manufacturer = m, StockQuantity = 90, CreatedDate = now, LastUpdated = now },
                new() { Name = "Guaifenesin Syrup", GenericName = "Guaifenesin", Description = "Expectorant to help loosen mucus.", Category = "Respiratory", UnitPrice = 70.00m, PacketPrice = 70.00m, UnitsPerPacket = 1, Manufacturer = m, StockQuantity = 85, CreatedDate = now, LastUpdated = now },
                new() { Name = "Metformin 500mg", GenericName = "Metformin", Description = "Helps control blood sugar in type 2 diabetes.", Category = "Diabetes", UnitPrice = 3.50m, PacketPrice = 35.00m, UnitsPerPacket = 10, Manufacturer = m, StockQuantity = 220, CreatedDate = now, LastUpdated = now },
                new() { Name = "Gliclazide 80mg", GenericName = "Gliclazide", Description = "Oral antidiabetic agent (use as prescribed).", Category = "Diabetes", UnitPrice = 4.00m, PacketPrice = 40.00m, UnitsPerPacket = 10, Manufacturer = m, StockQuantity = 180, CreatedDate = now, LastUpdated = now },
                new() { Name = "Amlodipine 5mg", GenericName = "Amlodipine", Description = "Used to manage high blood pressure.", Category = "Hypertension", UnitPrice = 3.00m, PacketPrice = 30.00m, UnitsPerPacket = 10, Manufacturer = m, StockQuantity = 200, CreatedDate = now, LastUpdated = now },
                new() { Name = "Losartan 50mg", GenericName = "Losartan", Description = "Used to manage high blood pressure.", Category = "Hypertension", UnitPrice = 6.00m, PacketPrice = 60.00m, UnitsPerPacket = 10, Manufacturer = m, StockQuantity = 170, CreatedDate = now, LastUpdated = now },
                new() { Name = "Atorvastatin 10mg", GenericName = "Atorvastatin", Description = "Helps manage cholesterol levels.", Category = "Cardiovascular", UnitPrice = 10.00m, PacketPrice = 100.00m, UnitsPerPacket = 10, Manufacturer = m, StockQuantity = 150, CreatedDate = now, LastUpdated = now },
                new() { Name = "Clopidogrel 75mg", GenericName = "Clopidogrel", Description = "Antiplatelet medicine (use as prescribed).", Category = "Cardiovascular", UnitPrice = 12.00m, PacketPrice = 120.00m, UnitsPerPacket = 10, Manufacturer = m, StockQuantity = 120, CreatedDate = now, LastUpdated = now },
                new() { Name = "Vitamin D3 1000IU", GenericName = "Cholecalciferol", Description = "Vitamin D supplement for bone health.", Category = "Vitamins", UnitPrice = 4.00m, PacketPrice = 40.00m, UnitsPerPacket = 10, Manufacturer = m, StockQuantity = 260, CreatedDate = now, LastUpdated = now },
                new() { Name = "Vitamin C 500mg", GenericName = "Ascorbic Acid", Description = "Vitamin C supplement.", Category = "Vitamins", UnitPrice = 3.00m, PacketPrice = 30.00m, UnitsPerPacket = 10, Manufacturer = m, StockQuantity = 280, CreatedDate = now, LastUpdated = now },
                new() { Name = "Multivitamin Tablets", GenericName = "Multivitamin", Description = "Daily multivitamin supplement.", Category = "Vitamins", UnitPrice = 5.00m, PacketPrice = 50.00m, UnitsPerPacket = 10, Manufacturer = m, StockQuantity = 200, CreatedDate = now, LastUpdated = now },
                new() { Name = "Calcium + Vitamin D", GenericName = "Calcium Carbonate + Cholecalciferol", Description = "Supports bone health.", Category = "Vitamins", UnitPrice = 8.00m, PacketPrice = 80.00m, UnitsPerPacket = 10, Manufacturer = m, StockQuantity = 190, CreatedDate = now, LastUpdated = now },
                new() { Name = "Zinc 20mg", GenericName = "Zinc Sulfate", Description = "Zinc supplement.", Category = "Vitamins", UnitPrice = 4.50m, PacketPrice = 45.00m, UnitsPerPacket = 10, Manufacturer = m, StockQuantity = 160, CreatedDate = now, LastUpdated = now },
                new() { Name = "Hydrocortisone 1% Cream", GenericName = "Hydrocortisone", Description = "Relieves itching and inflammation on skin (short-term use).", Category = "Dermatology", UnitPrice = 90.00m, PacketPrice = 90.00m, UnitsPerPacket = 1, Manufacturer = m, StockQuantity = 70, CreatedDate = now, LastUpdated = now },
                new() { Name = "Clotrimazole 1% Cream", GenericName = "Clotrimazole", Description = "Antifungal cream for skin infections.", Category = "Dermatology", UnitPrice = 110.00m, PacketPrice = 110.00m, UnitsPerPacket = 1, Manufacturer = m, StockQuantity = 65, CreatedDate = now, LastUpdated = now },

                // Additional default items
                new() { Name = "Naproxen 250mg", GenericName = "Naproxen", Description = "NSAID for pain and inflammation (use as directed).", Category = "Pain Relief", UnitPrice = 5.50m, PacketPrice = 55.00m, UnitsPerPacket = 10, Manufacturer = m, StockQuantity = 160, CreatedDate = now, LastUpdated = now },
                new() { Name = "Diclofenac 50mg", GenericName = "Diclofenac", Description = "NSAID for pain and inflammation (use as directed).", Category = "Pain Relief", UnitPrice = 4.80m, PacketPrice = 48.00m, UnitsPerPacket = 10, Manufacturer = m, StockQuantity = 170, CreatedDate = now, LastUpdated = now },
                new() { Name = "Pantoprazole 40mg", GenericName = "Pantoprazole", Description = "Proton pump inhibitor for acid-related problems.", Category = "Gastrointestinal", UnitPrice = 8.00m, PacketPrice = 80.00m, UnitsPerPacket = 10, Manufacturer = m, StockQuantity = 150, CreatedDate = now, LastUpdated = now },
                new() { Name = "Domperidone 10mg", GenericName = "Domperidone", Description = "Helps relieve nausea and vomiting (use as prescribed).", Category = "Gastrointestinal", UnitPrice = 4.00m, PacketPrice = 40.00m, UnitsPerPacket = 10, Manufacturer = m, StockQuantity = 120, CreatedDate = now, LastUpdated = now },
                new() { Name = "Ondansetron 4mg", GenericName = "Ondansetron", Description = "Anti-nausea medicine (use as prescribed).", Category = "Gastrointestinal", UnitPrice = 9.00m, PacketPrice = 90.00m, UnitsPerPacket = 10, Manufacturer = m, StockQuantity = 90, CreatedDate = now, LastUpdated = now },
                new() { Name = "Loperamide 2mg", GenericName = "Loperamide", Description = "Helps relieve acute diarrhea (short-term use).", Category = "Gastrointestinal", UnitPrice = 3.50m, PacketPrice = 35.00m, UnitsPerPacket = 10, Manufacturer = m, StockQuantity = 180, CreatedDate = now, LastUpdated = now },
                new() { Name = "Levocetirizine 5mg", GenericName = "Levocetirizine", Description = "Allergy relief for sneezing and itching.", Category = "Allergy", UnitPrice = 4.50m, PacketPrice = 45.00m, UnitsPerPacket = 10, Manufacturer = m, StockQuantity = 160, CreatedDate = now, LastUpdated = now },
                new() { Name = "Fexofenadine 120mg", GenericName = "Fexofenadine", Description = "Non-drowsy allergy relief.", Category = "Allergy", UnitPrice = 6.50m, PacketPrice = 65.00m, UnitsPerPacket = 10, Manufacturer = m, StockQuantity = 140, CreatedDate = now, LastUpdated = now },
                new() { Name = "Fluticasone Nasal Spray", GenericName = "Fluticasone", Description = "Nasal steroid spray for allergic rhinitis (use as directed).", Category = "Allergy", UnitPrice = 320.00m, PacketPrice = 320.00m, UnitsPerPacket = 1, Manufacturer = m, StockQuantity = 45, CreatedDate = now, LastUpdated = now },
                new() { Name = "Cetirizine Syrup", GenericName = "Cetirizine", Description = "Allergy relief syrup (use as directed).", Category = "Allergy", UnitPrice = 75.00m, PacketPrice = 75.00m, UnitsPerPacket = 1, Manufacturer = m, StockQuantity = 80, CreatedDate = now, LastUpdated = now },
                new() { Name = "Amoxicillin-Clavulanate 625mg", GenericName = "Amoxicillin + Clavulanic Acid", Description = "Antibiotic combination for bacterial infections (use as prescribed).", Category = "Antibiotics", UnitPrice = 18.00m, PacketPrice = 180.00m, UnitsPerPacket = 10, Manufacturer = m, StockQuantity = 90, CreatedDate = now, LastUpdated = now },
                new() { Name = "Cephalexin 500mg", GenericName = "Cephalexin", Description = "Cephalosporin antibiotic (use as prescribed).", Category = "Antibiotics", UnitPrice = 14.00m, PacketPrice = 140.00m, UnitsPerPacket = 10, Manufacturer = m, StockQuantity = 80, CreatedDate = now, LastUpdated = now },
                new() { Name = "Cefixime 200mg", GenericName = "Cefixime", Description = "Cephalosporin antibiotic (use as prescribed).", Category = "Antibiotics", UnitPrice = 25.00m, PacketPrice = 100.00m, UnitsPerPacket = 4, Manufacturer = m, StockQuantity = 75, CreatedDate = now, LastUpdated = now },
                new() { Name = "Clarithromycin 500mg", GenericName = "Clarithromycin", Description = "Macrolide antibiotic (use as prescribed).", Category = "Antibiotics", UnitPrice = 28.00m, PacketPrice = 84.00m, UnitsPerPacket = 3, Manufacturer = m, StockQuantity = 60, CreatedDate = now, LastUpdated = now },
                new() { Name = "Prednisolone 5mg", GenericName = "Prednisolone", Description = "Steroid for inflammation/allergy (use as prescribed).", Category = "Respiratory", UnitPrice = 3.00m, PacketPrice = 30.00m, UnitsPerPacket = 10, Manufacturer = m, StockQuantity = 120, CreatedDate = now, LastUpdated = now },
                new() { Name = "Insulin Regular 100IU/ml", GenericName = "Insulin (Regular)", Description = "Insulin for diabetes management (use as prescribed).", Category = "Diabetes", UnitPrice = 650.00m, PacketPrice = 650.00m, UnitsPerPacket = 1, Manufacturer = m, StockQuantity = 35, CreatedDate = now, LastUpdated = now },
                new() { Name = "Glucometer Test Strips", GenericName = "Blood Glucose Strips", Description = "Test strips for checking blood glucose levels.", Category = "Diabetes", UnitPrice = 25.00m, PacketPrice = 250.00m, UnitsPerPacket = 10, Manufacturer = m, StockQuantity = 140, CreatedDate = now, LastUpdated = now },
                new() { Name = "Hydrochlorothiazide 25mg", GenericName = "Hydrochlorothiazide", Description = "Diuretic for blood pressure control (use as prescribed).", Category = "Hypertension", UnitPrice = 3.20m, PacketPrice = 32.00m, UnitsPerPacket = 10, Manufacturer = m, StockQuantity = 130, CreatedDate = now, LastUpdated = now },
                new() { Name = "Bisoprolol 5mg", GenericName = "Bisoprolol", Description = "Beta blocker for blood pressure/heart conditions (use as prescribed).", Category = "Hypertension", UnitPrice = 5.00m, PacketPrice = 50.00m, UnitsPerPacket = 10, Manufacturer = m, StockQuantity = 110, CreatedDate = now, LastUpdated = now },
                new() { Name = "Mupirocin 2% Ointment", GenericName = "Mupirocin", Description = "Topical antibiotic for skin infections (use as directed).", Category = "Dermatology", UnitPrice = 140.00m, PacketPrice = 140.00m, UnitsPerPacket = 1, Manufacturer = m, StockQuantity = 55, CreatedDate = now, LastUpdated = now },
            };
        }
    }
}