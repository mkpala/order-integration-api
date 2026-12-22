#!/bin/sh
# Uygulama çalışırken: sh test.sh
set -u
url=http://localhost:5080/orders
id="T$$"
check() { # beklenen-kod gövde
  got=$(curl -s -o /dev/null -w '%{http_code}' -H 'Content-Type: application/json' -d "$2" "$url")
  [ "$got" = "$1" ] && echo "OK $got $2" || { echo "HATA beklenen=$1 gelen=$got $2"; exit 1; }
}
check 200 "{\"id\":\"$id\",\"amount\":10}"   # iki hata sonrası üçüncüde gider
check 200 "{\"id\":\"$id\",\"amount\":10}"   # tekrar gelen sipariş yeniden gönderilmez
check 400 "{\"id\":\"\",\"amount\":10}"
check 400 "{\"id\":\"x\",\"amount\":0}"
