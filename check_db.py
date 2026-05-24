import sqlite3
c = sqlite3.connect('well_fresh_pharma.db')
rows = c.execute('SELECT Id, Name, ImageUrl FROM Products ORDER BY Id').fetchall()
for r in rows:
    print(r)
c.close()
