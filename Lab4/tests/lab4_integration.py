# -*- coding: utf-8 -*-
"""ЛР4: інтеграційні перевірки реального TCP-сервера AutoService.
Запуск: python tests/lab4_integration.py (сервер має бути запущений).
Тести дозволено запускати лише на окремому тестовому сервері (порт 5051).
"""
import json
import socket
import uuid
import datetime
import sys
import os

HOST, PORT = "127.0.0.1", 5051
# Захист від випадкового запису тестових даних в основну базу.
if os.environ.get("AUTOSERVICE_TEST_MODE") != "isolated":
    sys.exit("Запускайте тести через Запустити_тести.bat (ізольована тестова БД).")
class Client:
    def __init__(self):
        self.sock = socket.create_connection((HOST, PORT), timeout=5)
        self.sock.settimeout(5)
        self.f = self.sock.makefile("rwb")
        self.token = None
    def send(self, command, data=None):
        req = {"Command": command, "Token": self.token, "Data": data}
        self.f.write((json.dumps(req, ensure_ascii=False)+"\n").encode())
        self.f.flush()
        raw = self.f.readline()
        if not raw: raise RuntimeError("Сервер закрив з'єднання")
        return json.loads(raw)
    def login(self, name, password):
        result = self.send("LOGIN", {"Login": name, "Password": password})
        if result["Ok"]: self.token = result["Data"]["Token"]
        return result
    def close(self):
        self.f.close()
        self.sock.close()

passed = failed = 0
def check(label, condition):
    global passed, failed
    if condition:
        passed += 1
        print(f"[PASS] {label}")
    else:
        failed += 1
        print(f"[FAIL] {label}")

def main():
    unique = uuid.uuid4().hex[:10]
    login1, login2 = "lab4a"+unique, "lab4b"+unique
    vin1, vin2 = "A"+unique.upper()+"123456", "B"+unique.upper()+"123456"
    # VIN має бути рівно 17 символів
    vin1, vin2 = vin1[:17].ljust(17,"1"), vin2[:17].ljust(17,"2")
    a, b, admin = Client(), Client(), Client()
    try:
        check("01. TCP PING", a.send("PING")["Ok"])
        check("02. Запит без авторизації заборонений", not a.send("GET_CARS")["Ok"])
        check("03. Реєстрація клієнта A", a.send("REGISTER", {"Name":"Тест А","Login":login1,"Password":"test123456"})["Ok"])
        check("04. Реєстрація клієнта B", b.send("REGISTER", {"Name":"Тест Б","Login":login2,"Password":"test123456"})["Ok"])
        check("05. Повторний логін не реєструється", not a.send("REGISTER", {"Name":"Тест","Login":login1,"Password":"test123456"})["Ok"])
        check("06. Неправильний пароль", not a.login(login1,"wrongpassword")["Ok"])
        check("07. Авторизація двох клієнтів", a.login(login1,"test123456")["Ok"] and b.login(login2,"test123456")["Ok"])
        check("08. Облік TCP-підключень", a.send("CONNECTION_INFO")["Data"]["ActiveClients"] >= 3)
        check("09. Додавання авто A", a.send("ADD_CAR", {"Vin":vin1,"Brand":"Toyota","Model":"Corolla","Year":2020})["Ok"])
        check("10. Некоректний VIN", not a.send("ADD_CAR", {"Vin":"123","Brand":"Toyota","Model":"Corolla","Year":2020})["Ok"])
        check("11. Додавання авто B", b.send("ADD_CAR", {"Vin":vin2,"Brand":"Honda","Model":"Civic","Year":2021})["Ok"])
        cars_a = a.send("GET_CARS")["Data"]
        cars_b = b.send("GET_CARS")["Data"]
        check("12. Ізоляція автомобілів", any(c["Vin"]==vin1 for c in cars_a) and not any(c["Vin"]==vin2 for c in cars_a) and any(c["Vin"]==vin2 for c in cars_b))
        date = (datetime.date.today()+datetime.timedelta(days=120)).isoformat()
        check("13. Створення запису", a.send("CREATE_ORDER", {"Vin":vin1,"Service":"Діагностика","Date":date})["Ok"])
        check("14. Заборона чужого авто", not b.send("CREATE_ORDER", {"Vin":vin1,"Service":"Діагностика","Date":date})["Ok"])
        check("15. Конфлікт зайнятої дати", not b.send("CREATE_ORDER", {"Vin":vin2,"Service":"Діагностика","Date":date})["Ok"])
        check("16. Клієнт не бачить усі замовлення", not a.send("GET_ALL_ORDERS")["Ok"])
        check("17. Адміністратор авторизується", admin.login("admin","admin123")["Ok"])
        orders = admin.send("GET_ALL_ORDERS")["Data"]
        found = next((o for o in orders if o["OwnerLogin"]==login1 and o["Date"]==date),None)
        check("18. Адміністратор бачить запис", found is not None)
        check("19. Адміністратор змінює статус", found is not None and admin.send("UPDATE_STATUS", {"Id":found["Id"],"Status":"У роботі"})["Ok"])
        check("20. Клієнт бачить змінений статус", any(o["Status"]=="У роботі" for o in a.send("GET_ORDERS")["Data"] if o["Date"]==date))
        check("21. Вихід із системи", a.send("LOGOUT")["Ok"])
        check("22. Після виходу токен недійсний", not a.send("GET_CARS")["Ok"])
    finally:
        for c in (a,b,admin):
            try: c.close()
            except Exception: pass
    print(f"\nРезультат: {passed} пройдено, {failed} провалено.")
    return 0 if failed==0 else 1

if __name__=="__main__":
    try: sys.exit(main())
    except (OSError, RuntimeError) as e:
        print("Не вдалося виконати тести. Запустіть AutoService.Server: ",e)
        sys.exit(2)
