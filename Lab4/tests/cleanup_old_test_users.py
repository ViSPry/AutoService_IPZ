# -*- coding: utf-8 -*-
"""Видаляє лише перевірені тестові облікові записи lab4a/lab4b.
Запускати після зупинки основного сервера, на резервній копії БД.
"""
import sqlite3, pathlib, sys, shutil, datetime, re
if len(sys.argv) != 2:
    sys.exit('Використання: python tests/cleanup_old_test_users.py ШЛЯХ_ДО_autoservice.db')
db = pathlib.Path(sys.argv[1]).resolve()
if not db.is_file(): sys.exit('Базу не знайдено: '+str(db))
con = sqlite3.connect(str(db), timeout=3)
try:
    users = con.execute("SELECT Login, Name FROM Clients WHERE (Login LIKE 'lab4a%' AND Name = 'Тест А') OR (Login LIKE 'lab4b%' AND Name = 'Тест Б')").fetchall()
    users = [(login,name) for login,name in users if re.fullmatch(r'lab4[ab][0-9a-f]{10}',login,re.I)]
    print('Буде видалено ТІЛЬКИ такі тестові облікові записи:')
    for login,name in users: print(' -',login,name)
    if not users: sys.exit('Тестових користувачів не знайдено.')
    print('Пов’язані автомобілі, замовлення та події журналу теж буде видалено.')
    if input('Для підтвердження введіть ВИДАЛИТИ: ').strip() != 'ВИДАЛИТИ': sys.exit('Скасовано.')
    backup=db.with_name(db.stem+'_backup_'+datetime.datetime.now().strftime('%Y%m%d_%H%M%S')+db.suffix)
    with sqlite3.connect(str(backup)) as dest: con.backup(dest)
    print('Резервна копія:',backup)
    with con:
        for login,_ in users:
            for table,field in [('RepairOrders','OwnerLogin'),('Cars','OwnerLogin'),('ActivityLog','Login'),('ActiveConnections','Login')]:
                con.execute(f'DELETE FROM {table} WHERE {field} = ?', (login,))
            con.execute('DELETE FROM Clients WHERE Login = ?', (login,))
    print('Очищено:',len(users),'тестових користувачів.')
finally: con.close()
