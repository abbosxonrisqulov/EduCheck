#!/bin/bash
# Har bir til uchun "salom" dasturini bajarib ko'radi: image to'g'ri qurilganini tekshirish uchun.
set -u
run() {
  local lang="$1" code="$2"
  local out
  out=$( { printf '%s\n' "$(printf '%s' "$code" | base64 -w0)"; printf '21\n'; } | educheck-run "$lang" 5000 262144)
  local stdout
  stdout=$(printf '%s\n' "$out" | sed -n 's/^stdout=//p' | base64 -d 2>/dev/null)
  if [ "$stdout" = "42" ]; then
    echo "OK    $lang"
  else
    echo "XATO  $lang"; printf '%s\n' "$out" | sed 's/^/      /'
    failed=1
  fi
}
failed=0
run python     'print(int(input()) * 2)'
run javascript 'const n = parseInt(require("fs").readFileSync(0, "utf8")); console.log(n * 2);'
run cpp        '#include <iostream>
int main() { int n; std::cin >> n; std::cout << n * 2 << std::endl; }'
run java       'import java.util.Scanner;
public class Main { public static void main(String[] a) { System.out.println(new Scanner(System.in).nextInt() * 2); } }'
run csharp     'using System;
class P { static void Main() { Console.WriteLine(int.Parse(Console.ReadLine()) * 2); } }'
run pascal     'var n: integer; begin readln(n); writeln(n * 2); end.'
exit $failed
