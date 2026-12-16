#!/usr/bin/env bash
# A check that text evidence is fit for use.
# It catches four kinds of damage: a byte order mark, a carriage return, a trailing space
# or tab, unreadable JSON. Exit code 0 only if everything is clean.
#
# The first trap. In the pattern for a trailing space, the sequence of a back
# slash and the letter t inside single quotes is NOT a tab: it is a set
# of a space, a backslash and the letter t, and then any line
# ending with the letter t counts as a violation, for example the word increment. Therefore the pattern
# is set in -P mode, where escape sequences are real. Checked
# by a measurement: on the word increment the ordinary mode gave 1 false violation,
# the -P mode gave 0.
#
# The second trap. The carriage return is counted BY BYTES through tr and not through
# grep. The reason: in this environment the carriage return character is lost when an argument
# is passed, the pattern degenerates and gives a wrong answer. Checked by a measurement:
# a completely clean file got 109 false violations with 0 carriage return
# bytes, while a file with a real carriage return got 0 matches with
# 2 real bytes.
set -u
fail=0
dir="${1:?нужен каталог}"

# The product writes the attempt receipts with a carriage return: this is its normal
# behaviour, we neither check nor edit them, otherwise it would be a forgery
# of an artifact. Binary outputs are not text evidence either.
skip_crlf_allowed='[.]claim$|[.]bin$'

for f in $(find "$dir" -type f \( -name '*.md' -o -name '*.json' -o -name '*.txt' -o -name '*.sh' -o -name '*.log' -o -name '*.cs' -o -name '*.csproj' -o -name '*.ps1' \) | sort); do
  # 1. A byte order mark in the first three bytes.
  if [ "$(head -c 3 "$f" | od -An -tx1 | tr -d ' \n')" = "efbbbf" ]; then
    echo "ПОРЧА метка-порядка-байт: $f"; fail=1
  fi
  # 2. A carriage return, counted by bytes.
  if printf '%s' "$f" | grep -qE "$skip_crlf_allowed"; then :; else
    n=$(tr -cd '\r' < "$f" | wc -c | tr -d ' ')
    if [ "${n:-0}" -gt 0 ]; then echo "ПОРЧА возврат-каретки ($n байт): $f"; fail=1; fi
  fi
  # 3. A trailing space or tab. The -P mode is mandatory.
  n=$(grep -cP '[ \t]+$' "$f" || true)
  if [ "${n:-0}" -gt 0 ]; then echo "ПОРЧА концевой-пробел ($n строк): $f"; fail=1; fi
  # 4. Parsing the JSON.
  case "$f" in
    *.json)
      if ! python -c "import json,sys,io; json.load(io.open(sys.argv[1],encoding='utf-8'))" "$f" 2>/dev/null; then
        echo "ПОРЧА json-не-разбирается: $f"; fail=1
      fi
      ;;
  esac
done

if [ "$fail" -eq 0 ]; then echo "ЧИСТО: все текстовые доказательства пригодны"; fi
exit "$fail"
