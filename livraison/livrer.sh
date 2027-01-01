#!/bin/bash
# livrer.sh : export Windows, archive en parties de 95 Mo, branche « godot » du dépôt de livraison (sans toucher à main)
set -e
G=/home/user/godot; P=$G/BlightedGodot; L=$G/livre; W=$G/envoi; N=BlightedHorizonGodot; DEPOT=/home/user/echoc-of-desolation-
ATTR="Co-Authored-By: Claude Opus 5.6 <noreply@anthropic.com>
Claude-Session: https://claude.ai/code/session_01XTmRwG7XgQT2eSfbRaJvtG"
if [ "$1" != envoyer ]; then
  rm -rf $L; mkdir -p $L; cd $P
  flock $G/rendu.lock timeout 500 $G/godot --headless --path . --export-release Windows $L/$N.exe > $G/export.log 2>&1 || { tail -20 $G/export.log; exit 1; }
  grep -E "ERROR|SCRIPT" $G/export.log | sort | uniq -c | head; cp CREDITS.txt $L/; ls -la $L
  [ -s $L/$N.exe ] && [ -s $L/$N.pck ] || { echo EXPORT_KO; exit 1; }
  rm -rf $W; mkdir -p $W; cd $L; rm -f $G/jeu.zip; zip -q -1 -r $G/jeu.zip .; rm -rf $L
  cd $W; split -b 95000000 -d -a 2 --numeric-suffixes=1 $G/jeu.zip $N.part
  PARTS=$(ls $N.part* | wc -l); T=$(stat -c %s $G/jeu.zip); H=$(sha256sum $G/jeu.zip | cut -c1-64 | tr a-f A-F); rm $G/jeu.zip
  sed -E "s/^\\\$name = .*/\$name = '$N'/; s/^\\\$expectedParts = .*/\$expectedParts = $PARTS/; s/^\\\$expectedSize = .*/\$expectedSize = $T/; s/^\\\$expectedHash = .*/\$expectedHash = '$H'/; s/Blighted Horizon\.lnk/Blighted Horizon Godot.lnk/; s/« Blighted Horizon »/« Blighted Horizon Godot »/; s/BLIGHTED HORIZON - installation/BLIGHTED HORIZON (version Godot) - installation/" $DEPOT/installer.ps1 > installer.ps1
  cp $DEPOT/INSTALLER.bat .; cp $P/CREDITS.txt .; cp $P/livraison/LISEZ-MOI.md README.md
  echo "* -text" > .gitattributes
  [ "$(cat $N.part* | sha256sum | cut -c1-64 | tr a-f A-F)" = "$H" ] && echo "EMBALLAGE OK $PARTS parties $((T/1000000)) Mo"; du -sh $W; exit 0
fi
cd $W; rm -rf .git; git init -q -b godot; git config user.name Claude; git config user.email noreply@anthropic.com
git remote add origin "$(git -C $DEPOT remote get-url origin)"
pousser() { for i in 1 2 3 4; do git push -q -f origin godot:refs/heads/godot && return; sleep $((i*8)); done; echo ENVOI_KO; exit 1; }
# envoi par lots de deux parties, l'installeur en dernier
set -- $N.part*
while [ $# -gt 0 ]; do git add "${@:1:2}"; git commit -q -m "Version Godot : parties $1

$ATTR"; pousser; echo "$1 $(date +%H:%M)"; shift $(( $# < 2 ? $# : 2 )); done
git add -A; git commit -q -m "Blighted Horizon, version Godot

$ATTR"; pousser
echo ENVOI $(git rev-parse HEAD | cut -c1-12) $(git ls-remote origin refs/heads/godot | cut -c1-12)
