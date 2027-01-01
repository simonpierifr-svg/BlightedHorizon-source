#!/bin/bash
# lancer.sh <étape> [options clé=valeur...] : un essai du robot, sans image. Journal complet dans $J.
D=/tmp/claude-0/s/856564966519/scratchpad/testeur; Q=$D/donnees_${1//+/_}${2//=/}; mkdir -p $Q; export XDG_DATA_HOME=$Q; find $Q -name 'partie.json*' -delete;   # réglages du joueur non touchés
 J=$D/${1//+/_}${2:+_${2//=/}}.log
cd /home/user/godot/BlightedGodot; timeout 60 ../godot --headless --path . --check-only -s res://essais_partie/partie.gd > $J 2>&1; if grep -q "Parse Error" $J; then grep -A1 "Parse Error" $J; exit 9; fi
( while sleep 3; do [ -e $J.fin ] && break; grep -q 'partie.gd:' $J 2>/dev/null && grep -q 'SCRIPT ERROR' $J && { sleep 2; kill $(cat $J.pid) 2>/dev/null; break; }; done ) & rm -f $J.fin
timeout ${DELAI:-550} ../godot --headless --fixed-fps 30 --path . res://essais_partie/partie.tscn -- etape=$1 "${@:2}" > $J 2>&1 & echo $! > $J.pid; wait $!; C=$?; touch $J.fin
grep -E "^BH_PARTIE" $J; echo "code $C"; echo "== erreurs et avertissements (regroupés)"; grep -E "ERROR|WARNING" $J | sed -E 's/[0-9]+/N/g' | sort | uniq -c | sort -rn | head -${N:-12}; grep -A1 -E "SCRIPT ERROR|Parse Error" $J | head -12
