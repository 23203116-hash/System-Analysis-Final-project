import sqlite3

# Wikimedia Commons direct image URLs (verified file names from search)
# Format: https://commons.wikimedia.org/wiki/Special:FilePath/<filename>
# This redirects to the actual image file - works reliably

def wiki(filename):
    return f"https://commons.wikimedia.org/wiki/Special:FilePath/{filename}"

images = {
    # Paracetamol / Napa group
    5:  wiki("Paracetamol_650.jpg"),           # Napa (Paracetamol)
    9:  wiki("Panadol_500_mg.jpg"),             # Paracetamol 500mg

    # Aspirin group
    1:  wiki("Aspirin.jpg"),                    # Aspirin
    11: wiki("Aspirin.jpg"),                    # Aspirin 75mg

    # Amoxicillin / Antibiotics group
    2:  wiki("Amoxicillin_500mg_capsules_on_a_plate_(Sandoz).jpg"),
    18: wiki("Amoxicillin_500mg_capsules_on_a_plate_(Sandoz).jpg"),  # Azithromycin
    19: wiki("Antibiotic_pills.jpg"),           # Ciprofloxacin
    20: wiki("Antibiotic_pills.jpg"),           # Metronidazole
    21: wiki("Antibiotic_pills.jpg"),           # Doxycycline
    49: wiki("Pink_Amoxicillin_Pills_(875_mg)_(RX_763)_(31253739).jpg"),
    50: wiki("Antibiotic_pills.jpg"),           # Cephalexin
    51: wiki("Antibiotic_pills.jpg"),           # Cefixime
    52: wiki("Antibiotic_pills.jpg"),           # Clarithromycin

    # Ibuprofen / Pain Relief group
    10: wiki("Ibuprofen_400.jpg"),
    39: wiki("Ibuprofen_400.jpg"),              # Naproxen
    40: wiki("Ibuprofen_400.jpg"),              # Diclofenac

    # Vitamins group
    3:  wiki("Vitamin_D_supplement_tablets.jpg"),
    32: wiki("Vitamin_D_supplement_tablets.jpg"),
    33: wiki("Vitamin_C_supplement.jpg"),
    34: wiki("Vitamin_D_supplement_tablets.jpg"),
    35: wiki("Vitamin_D_supplement_tablets.jpg"),
    36: wiki("Vitamin_D_supplement_tablets.jpg"),
    7:  wiki("Vitamin_C_supplement.jpg"),       # Ceevit (Vitamin C)

    # Allergy group
    12: wiki("Cetirizine_10mg_tablets.jpg"),
    13: wiki("Cetirizine_10mg_tablets.jpg"),
    45: wiki("Cetirizine_10mg_tablets.jpg"),
    46: wiki("Cetirizine_10mg_tablets.jpg"),
    47: wiki("Cetirizine_10mg_tablets.jpg"),
    48: wiki("Cetirizine_10mg_tablets.jpg"),

    # Gastrointestinal group
    14: wiki("Omeprazole_20mg_capsules.jpg"),
    15: wiki("Omeprazole_20mg_capsules.jpg"),
    16: wiki("Omeprazole_20mg_capsules.jpg"),
    41: wiki("Omeprazole_20mg_capsules.jpg"),
    42: wiki("Omeprazole_20mg_capsules.jpg"),
    43: wiki("Omeprazole_20mg_capsules.jpg"),
    44: wiki("Omeprazole_20mg_capsules.jpg"),
    17: wiki("Oral_Rehydration_Salts.jpg"),

    # Respiratory group
    22: wiki("Salbutamol_inhaler.jpg"),
    23: wiki("Montelukast_10mg_tablets.jpg"),
    24: wiki("Oral_Rehydration_Salts.jpg"),
    25: wiki("Oral_Rehydration_Salts.jpg"),
    53: wiki("Prednisolone_5mg_tablets.jpg"),

    # Diabetes group
    26: wiki("Metformin_500mg_Tablets.jpg"),
    27: wiki("Metformin_500mg_Tablets.jpg"),
    54: wiki("Insulin_syringe.jpg"),
    55: wiki("Blood_glucose_meter.jpg"),

    # Hypertension / Cardiovascular group
    28: wiki("Amlodipine_5mg_tablets.jpg"),
    29: wiki("Losartan_50mg_tablets.jpg"),
    30: wiki("Atorvastatin_10mg_tablets.jpg"),
    31: wiki("Clopidogrel_75mg_tablets.jpg"),
    56: wiki("Hydrochlorothiazide_25mg_tablets.jpg"),
    57: wiki("Bisoprolol_5mg_tablets.jpg"),

    # Dermatology group
    37: wiki("Hydrocortisone_cream.jpg"),
    38: wiki("Clotrimazole_cream.jpg"),
    58: wiki("Mupirocin_ointment.jpg"),
}

c = sqlite3.connect('well_fresh_pharma.db')
updated = 0
for pid, url in images.items():
    result = c.execute("UPDATE Products SET ImageUrl=? WHERE Id=?", (url, pid))
    updated += result.rowcount
c.commit()
print(f"Updated {updated} products with image URLs")
c.close()
