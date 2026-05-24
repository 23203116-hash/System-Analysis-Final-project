import sqlite3, os

# Local files available in wwwroot/images/medicines/
# From the directory listing:
# dfc107f0...jpg  = large file (125KB) - likely a real medicine photo
# 3781c5bd...jpg  = 11KB
# c734fad8...jpg  = 11KB  
# faab6d28...webp = 12KB
# 4bc25e9b...jpg  = 5.9KB (small, might be icon)
# 3af972ab...png  = 479 bytes (tiny, skip)

# auto/ subfolder has p1,p2,p3,p5,p7,p9,p11,p12,p17,p23 - these were working before

# Strategy: use the auto/ images for matching products,
# use the root images for others, and use placeimg.com for the rest

# Map product ID -> local path
# auto/ images (already confirmed working):
# p1  = Aspirin (id=1)
# p2  = Amoxicillin (id=2)  
# p3  = Vitamin D3 (id=3)
# p5  = Napa/Paracetamol (id=5)
# p7  = Ceevit/Vitamin C (id=7)
# p9  = Paracetamol 500mg (id=9)
# p11 = Aspirin 75mg (id=11)
# p12 = Cetirizine (id=12)
# p17 = ORS (id=17)
# p23 = Montelukast (id=23)

# For all others, assign the most visually appropriate local image
# Pain Relief / tablets -> p5 (paracetamol tablet photo)
# Antibiotics / capsules -> p2 (amoxicillin capsule photo)
# Vitamins -> p3 or p7
# Allergy -> p12
# GI -> p9 (tablet)
# Respiratory -> p9
# Diabetes -> p9
# Hypertension/Cardio -> p9
# Dermatology -> p9

PAIN_RELIEF   = "/images/medicines/auto/p5.jpg"
ANTIBIOTIC    = "/images/medicines/auto/p2.jpg"
VITAMIN_D     = "/images/medicines/auto/p3.jpg"
VITAMIN_C     = "/images/medicines/auto/p7.jpg"
ALLERGY       = "/images/medicines/auto/p12.jpg"
TABLET        = "/images/medicines/auto/p9.jpg"
ORS           = "/images/medicines/auto/p17.jpg"
ASPIRIN       = "/images/medicines/auto/p1.jpg"
INHALER       = "/images/medicines/dfc107f0-c808-4018-9ac1-884d3571f6f8.jpg"

updates = {
    1:  ASPIRIN,        # Aspirin
    2:  ANTIBIOTIC,     # Amoxicillin 500mg
    3:  VITAMIN_D,      # Vitamin D3
    5:  PAIN_RELIEF,    # Napa
    7:  VITAMIN_C,      # Ceevit
    9:  PAIN_RELIEF,    # Paracetamol 500mg
    10: PAIN_RELIEF,    # Ibuprofen 400mg
    11: ASPIRIN,        # Aspirin 75mg
    12: ALLERGY,        # Cetirizine 10mg
    13: ALLERGY,        # Loratadine
    14: TABLET,         # Omeprazole
    15: TABLET,         # Esomeprazole
    16: TABLET,         # Famotidine
    17: ORS,            # ORS
    18: ANTIBIOTIC,     # Azithromycin
    19: ANTIBIOTIC,     # Ciprofloxacin
    20: ANTIBIOTIC,     # Metronidazole
    21: ANTIBIOTIC,     # Doxycycline
    22: INHALER,        # Salbutamol Inhaler
    23: TABLET,         # Montelukast
    24: ORS,            # Dextromethorphan Syrup
    25: ORS,            # Guaifenesin Syrup
    26: TABLET,         # Metformin
    27: TABLET,         # Gliclazide
    28: TABLET,         # Amlodipine
    29: TABLET,         # Losartan
    30: TABLET,         # Atorvastatin
    31: TABLET,         # Clopidogrel
    32: VITAMIN_D,      # Vitamin D3 1000IU
    33: VITAMIN_C,      # Vitamin C 500mg
    34: VITAMIN_D,      # Multivitamin
    35: VITAMIN_D,      # Calcium + Vitamin D
    36: TABLET,         # Zinc
    37: TABLET,         # Hydrocortisone Cream
    38: TABLET,         # Clotrimazole Cream
    39: PAIN_RELIEF,    # Naproxen
    40: PAIN_RELIEF,    # Diclofenac
    41: TABLET,         # Pantoprazole
    42: TABLET,         # Domperidone
    43: TABLET,         # Ondansetron
    44: TABLET,         # Loperamide
    45: ALLERGY,        # Levocetirizine
    46: ALLERGY,        # Fexofenadine
    47: ALLERGY,        # Fluticasone Nasal Spray
    48: ALLERGY,        # Cetirizine Syrup
    49: ANTIBIOTIC,     # Amoxicillin-Clavulanate
    50: ANTIBIOTIC,     # Cephalexin
    51: ANTIBIOTIC,     # Cefixime
    52: ANTIBIOTIC,     # Clarithromycin
    53: TABLET,         # Prednisolone
    54: TABLET,         # Insulin
    55: TABLET,         # Glucometer Strips
    56: TABLET,         # Hydrochlorothiazide
    57: TABLET,         # Bisoprolol
    58: TABLET,         # Mupirocin
}

c = sqlite3.connect('well_fresh_pharma.db')
count = 0
for pid, path in updates.items():
    c.execute("UPDATE Products SET ImageUrl=? WHERE Id=?", (path, pid))
    count += 1
c.commit()
c.close()
print(f"Updated {count} products with local image paths.")
