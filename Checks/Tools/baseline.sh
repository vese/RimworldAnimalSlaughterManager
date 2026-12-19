#!/usr/bin/env bash
# Judges the run of a harness before the first mutation of a set: it must be green, a red one "catches" every
# mutation. A mutation runner of this copy runs its harness once and hands the result here.
#   baseline.sh <set> <version> <exit code of the harness> <log of the run>
# Prints `baseline: green | <summary line>` and exits 0, or `baseline: RED | <reason>` with the set's last line in the
# form the runners use, `mutate-<set> <version>: caught 0, not caught 0 (the harness is red before any mutation)`, and
# exits 1.
set -u
set_name="$1"; version="$2"; code="$3"; log="$4"
reason=
if [ "$code" -ne 0 ]; then
  reason="exit $code"
fi
if grep -qE '^FAIL|Unhandled' "$log"; then
  reason="${reason:+$reason, }$(grep -E '^FAIL|Unhandled' "$log" | head -1 | cut -c1-200)"
fi
if [ -n "$reason" ]; then
  echo "baseline: RED | the harness is not green before any mutation | $reason"
  echo "mutate-$set_name $version: caught 0, not caught 0 (the harness is red before any mutation)"
  exit 1
fi
echo "baseline: green | $(grep -vE '^  <|^ok  ' "$log" | tail -1 | cut -c1-160)"
