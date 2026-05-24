import sqlite3, urllib.request, os, hashlib, time

# Map category/generic to a single representative image per group
# Using direct Wikimedia upload URLs (not Special:FilePath redirects)
CATEGORY_IMAGES = {
    "paracetamol":   "https://upload.wikimedia.org/wikipedia/commons/thumb/a/a6/Paracetamol_tablets.jpg/320px-Paracetamol_tablets.jpg",
    "aspirin":       "https://upload.wikimedia.org/wikipedia/commons/thumb/2/2e/Aspirin-Bayer.jpg/320px-Aspirin-Bayer.jpg",
    "ibuprofen":     "https://upload.wikimedia.org/wikipedia/commons/thumb/5/5e/Ibuprofen_200mg_Tablets.jpg/320px-Ibuprofen_200mg_Tablets.jpg",
    "amoxicillin":   "https://upload.wikimedia.org/wikipedia/commons/thumb/4/4c/Amoxicillin_500mg_capsules_on_a_plate_%28Sandoz%29.jpg/320px-Amoxicillin_500mg_capsules_on_a_plate_%28Sandoz%29.jpg",
    "antibiotic":    "https://upload.wikimedia.org/wikipedia/commons/thumb/b/b5/Antibiotic_pills.jpg/320px-Antibiotic_pills.jpg",
    "vitamin_c":     "https://upload.wikimedia.org/wikipedia/commons/thumb/9/9e/Vitamin_C_supplement.jpg/320px-Vitamin_C_supplement.jpg",
    "vitamin_d":     "https://upload.wikimedia.org/wikipedia/commons/thumb/7/7c/Vitamin_D_supplement_tablets.jpg/320px-Vitamin_D_supplement_tablets.jpg",
    "multivitamin":  "https://upload.wikimedia.org/wikipedia/commons/thumb/7/7c/Vitamin_D_supplement_tablets.jpg/320px-Vitamin_D_supplement_tablets.jpg",
    "cetirizine":    "https://upload.wikimedia.org/wikipedia/commons/thumb/b/b4/Cetirizine_10mg_tablets.jpg/320px-Cetirizine_10mg_tablets.jpg",
    "omeprazole":    "https://upload.wikimedia.org/wikipedia/commons/thumb/6/6e/Omeprazole_20mg_capsules.jpg/320px-Omeprazole_20mg_capsules.jpg",
    "metformin":     "https://upload.wikimedia.org/wikipedia/commons/thumb/f/f5/Metformin_500mg_Tablets.jpg/320px-Metformin_500mg_Tablets.jpg",
    "inhaler":       "https://upload.wikimedia.org/wikipedia/commons/thumb/a/a3/Salbutamol_inhaler.jpg/320px-Salbutamol_inhaler.jpg",
    "ors":           "https://upload.wikimedia.org/wikipedia/commons/thumb/e/e3/Oral_Rehydration_Salts.jpg/320px-Oral_Rehydration_Salts.jpg",
    "tablet":        "https://upload.wikimedia.org/wikipedia/commons/thumb/3/3e/Paracetamol_tablets.jpg/320px-Paracetamol_tablets.jpg",
    "capsule":       "https://upload.wikimedia.org/wikipedia/commons/thumb/4/4c/Amoxicillin_500mg_capsules_on_a_plate_%28Sandoz%29.jpg/320px-Amoxicillin_500mg_capsules_on_a_plate_%28Sandoz%29.jpg",
    "cream":         "https://upload.wikimedia.org/wikipedia/commons/thumb/3/3e/Paracetamol_tablets.jpg/320px-Paracetamol_tablets.jpg",
    "syrup":         "https://upload.wikimedia.org/wikipedia/commons/thumb/e/e3/Oral_Rehydration_Salts.jpg/320px-Oral_Rehydration_Salts.jpg",
    "insulin":       "https://upload.wikimedia.org/wikipedia/commons/thumb/3/3e/Paracetamol_tablets.jpg/320px-Paracetamol_tablets.jpg",
    "default":       "https://upload.wikimedia.org/wikipedia/commons/thumb/3/3e/Paracetamol_tablets.jpg/320px-Paracetamol_tablets.jpg",
}

# Per-product overrides: id -> url key from CATEGORY_IMAGES
PRODUCT_MAP = {
    1:  "aspirin",       # Aspirin
    2:  "amoxicillin",   # Amoxicillin 500mg
    3:  "vitamin_d",     # Vitamin D3
    5:  "paracetamol",   # Napa
    7:  "vitamin_c",     # Ceevit
    9:  "paracetamol",   # Paracetamol 500mg
    10: "ibuprofen",     # Ibuprofen 400mg
    11: "aspirin",       # Aspirin 75mg
    12: "cetirizine",    # Cetirizine 10mg
    13: "cetirizine",    # Loratadine
    14: "omeprazole",    # Omeprazole
    15: "omeprazole",    # Esomeprazole
    16: "omeprazole",    # Famotidine
    17: "ors",           # ORS
    18: "antibiotic",    # Azithromycin
    19: "antibiotic",    # Ciprofloxacin
    20: "antibiotic",    # Metronidazole
    21: "antibiotic",    # Doxycycline
    22: "inhaler",       # Salbutamol Inhaler
    23: "tablet",        # Montelukast
    24: "syrup",         # Dextromethorphan Syrup
    25: "syrup",         # Guaifenesin Syrup
    26: "metformin",     # Metformin
    27: "metformin",     # Gliclazide
    28: "tablet",        # Amlodipine
    29: "tablet",        # Losartan
    30: "tablet",        # Atorvastatin
    31: "tablet",        # Clopidogrel
    32: "vitamin_d",     # Vitamin D3 1000IU
    33: "vitamin_c",     # Vitamin C 500mg
    34: "multivitamin",  # Multivitamin
    35: "vitamin_d",     # Calcium + Vitamin D
    36: "tablet",        # Zinc
    37: "cream",         # Hydrocortisone Cream
    38: "cream",         # Clotrimazole Cream
    39: "ibuprofen",     # Naproxen
    40: "ibuprofen",     # Diclofenac
    41: "omeprazole",    # Pantoprazole
    42: "omeprazole",    # Domperidone
    43: "omeprazole",    # Ondansetron
    44: "omeprazole",    # Loperamide
    45: "cetirizine",    # Levocetirizine
    46: "cetirizine",    # Fexofenadine
    47: "cetirizine",    # Fluticasone Nasal Spray
    48: "syrup",         # Cetirizine Syrup
    49: "amoxicillin",   # Amoxicillin-Clavulanate
    50: "antibiotic",    # Cephalexin
    51: "antibiotic",    # Cefixime
    52: "antibiotic",    # Clarithromycin
    53: "tablet",        # Prednisolone
    54: "insulin",       # Insulin
    55: "tablet",        # Glucometer Strips
    56: "tablet",        # Hydrochlorothiazide
    57: "tablet",        # Bisoprolol
    58: "cream",         # Mupirocin
}

save_dir = os.path.join("wwwroot", "images", "medicines", "auto")
os.makedirs(save_dir, exist_ok=True)

headers = {"User-Agent": "Mozilla/5.0 (compatible; WellFreshPharma/1.0)"}

# Download each unique image once
downloaded = {}
for key, url in CATEGORY_IMAGES.items():
    fname = f"{key}.jpg"
    fpath = os.path.join(save_dir, fname)
    if os.path.exists(fpath) and os.path.getsize(fpath) > 5000:
        downloaded[key] = f"/images/medicines/auto/{fname}"
        print(f"  [skip] {key} already exists")
        continue
    try:
        req = urllib.request.Request(url, headers=headers)
        with urllib.request.urlopen(req, timeout=15) as resp:
            data = resp.read()
        if len(data) < 5000:
            print(f"  [warn] {key} too small ({len(data)} bytes), skipping")
            continue
        with open(fpath, "wb") as f:
            f.write(data)
        downloaded[key] = f"/images/medicines/auto/{fname}"
        print(f"  [ok]   {key} -> {len(data)} bytes")
        time.sleep(0.3)
    except Exception as e:
        print(f"  [err]  {key}: {e}")

# Update DB
c = sqlite3.connect("well_fresh_pharma.db")
updated = 0
for pid, cat_key in PRODUCT_MAP.items():
    local_path = downloaded.get(cat_key)
    if local_path:
        c.execute("UPDATE Products SET ImageUrl=? WHERE Id=?", (local_path, pid))
        updated += c.execute("SELECT changes()").fetchone()[0]

c.commit()
c.close()
print(f"\nDone. Updated {updated} products in DB.")
