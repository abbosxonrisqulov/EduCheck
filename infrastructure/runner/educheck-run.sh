#!/bin/bash
# EduCheck sandbox ichidagi bajaruvchi.
#   Foydalanish: educheck-run <til> <vaqt_limiti_ms> <xotira_limiti_kb>
#   stdin: 1-qator = manba kodi (base64), qolgani = dasturning kirishi.
# Chiqish (stdout): "EDUCHECK-RESULT" qatori, keyin key=value qatorlar. Matnlar base64'da.
# Natijani tasniflash (TLE/MLE/RE) backend'da qilinadi: bu skript faqat xom o'lchovlarni beradi.
set -u

lang="$1"
time_limit_ms="$2"
memory_limit_kb="$3"

box=/box
cd "$box" || exit 1

IFS= read -r source_b64 || true
cat > "$box/input.txt"

case "$lang" in
  python)     src=main.py ;;
  javascript) src=main.js ;;
  cpp)        src=main.cpp ;;
  java)       src=Main.java ;;
  csharp)     src=main.cs ;;
  pascal)     src=main.pas ;;
  *) echo "EDUCHECK-RESULT"; echo "phase=setup"; echo "error=$(printf 'Noma%s til: %s' "'lum" "$lang" | base64 -w0)"; exit 0 ;;
esac

if ! printf '%s' "$source_b64" | base64 -d > "$box/$src" 2>/dev/null; then
  echo "EDUCHECK-RESULT"; echo "phase=setup"; echo "error=$(printf 'Manba kodi base64 emas' | base64 -w0)"; exit 0
fi

# Chiqish fayllari hajmi limiti (KB): katta chiqish bilan diskni to'ldirishning oldini oladi.
output_limit_kb=8192

emit() {
  # $1 = phase, $2 = exit code
  echo "EDUCHECK-RESULT"
  echo "phase=$1"
  echo "exit=$2"
  if [ -f "$box/time.txt" ]; then
    # GNU time: signal bilan tugaganda birinchi qatorda izoh bo'ladi, raqamlar oxirgi qatorda.
    read -r user_s sys_s wall_s rss_kb < <(tail -n 1 "$box/time.txt")
    echo "cpu_ms=$(awk -v u="${user_s:-0}" -v s="${sys_s:-0}" 'BEGIN { printf "%d", (u + s) * 1000 }')"
    echo "wall_ms=$(awk -v w="${wall_s:-0}" 'BEGIN { printf "%d", w * 1000 }')"
    echo "memory_kb=${rss_kb:-0}"
  fi
  echo "time_limit_ms=$time_limit_ms"
  echo "wall_limit_ms=$wall_limit_ms"
  for f in compile stdout stderr; do
    if [ -s "$box/$f.txt" ]; then
      echo "$f=$(head -c 1048576 "$box/$f.txt" | base64 -w0)"
    fi
  done
}

# Devor vaqti limiti: Judge0 kabi CPU limitining 2 baravari + 1 s (kirish/chiqishni kutish uchun zaxira).
wall_limit_ms=$(( time_limit_ms * 2 + 1000 ))
wall_limit_s=$(awk -v ms="$wall_limit_ms" 'BEGIN { printf "%.3f", ms / 1000 }')
cpu_limit_s=$(( (time_limit_ms + 999) / 1000 + 1 ))

# 1) Kompilyatsiya (alohida, kengroq limitlar bilan; vaqti baholanmaydi).
compile_cmd=""
case "$lang" in
  cpp)    compile_cmd="g++ -O2 -std=c++17 -pipe -o main main.cpp" ;;
  java)   compile_cmd="javac -J-Xmx256m -J-XX:+UseSerialGC -encoding UTF-8 Main.java" ;;
  csharp) compile_cmd="mcs -nologo -optimize+ -out:main.exe main.cs" ;;
  pascal) compile_cmd="fpc -O2 -v0 -omain main.pas" ;;
esac

if [ -n "$compile_cmd" ]; then
  ( ulimit -f "$output_limit_kb"; timeout -k 2 30 bash -c "$compile_cmd" ) > "$box/compile.txt" 2>&1
  code=$?
  if [ "$code" -ne 0 ] || { [ "$lang" = "pascal" ] && [ ! -x "$box/main" ]; }; then
    emit compile "$code"
    exit 0
  fi
fi

# 2) Bajarish.
case "$lang" in
  python)     run_cmd="exec python3 main.py" ;;
  javascript) run_cmd="exec node --stack-size=65500 main.js" ;;
  cpp|pascal) run_cmd="exec ./main" ;;
  java)       run_cmd="exec java -XX:+UseSerialGC -XX:TieredStopAtLevel=1 -XX:MaxRAM=${memory_limit_kb}k -Xss64m -cp . Main" ;;
  csharp)     run_cmd="exec mono main.exe" ;;
esac

# Java'da CPU limiti JIT/GC iplari tufayli kengroq (o'lchangan vaqt baribir limit bilan solishtiriladi).
[ "$lang" = "java" ] && cpu_limit_s=$(( cpu_limit_s * 2 ))

/usr/bin/time -f '%U %S %e %M' -o "$box/time.txt" \
  timeout -k 1 "$wall_limit_s" \
  bash -c "ulimit -t $cpu_limit_s; ulimit -f $output_limit_kb; $run_cmd" \
  < "$box/input.txt" > "$box/stdout.txt" 2> "$box/stderr.txt"
code=$?

emit run "$code"
exit 0
