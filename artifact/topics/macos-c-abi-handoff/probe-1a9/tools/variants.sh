#!/bin/bash
W=$HOME/Desktop/ntk-macos-1a9-probe
t() { echo "$1-$(date -u +%Y%m%dT%H%M%SZ)"; }
for spec in "x0 0 at0 0 team" "x2 2 at2 0 team" "x3 3 at3 0 team" "h0 1 hr-noent 1 team" "hj 1 hr-jit 1 team com.apple.security.cs.allow-jit" "hadhoc 1 hr-adhoc 1 adhoc com.apple.security.cs.allow-jit"; do
  set -- $spec
  echo "######## $1"
  "$W/tools/make_app.sh" "$1" "$2" "$(t "$3")" "$4" "$5" "${6:-}"
  echo "variant $1 exit=$?"
done
