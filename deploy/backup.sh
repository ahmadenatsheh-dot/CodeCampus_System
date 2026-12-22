#!/usr/bin/env bash
# Single-host MySQL 8.4 + local image store. Run with writes paused.
set -euo pipefail
umask 077
: "${DB_NAME:?}" "${MYSQL_CNF:?}" "${MEDIA_DIR:?}" "${BACKUP_DIR:?}"
[[ $DB_NAME =~ ^[a-zA-Z0-9_]+$ && -r "$MYSQL_CNF" && -d "$MEDIA_DIR" ]]
media=$(realpath "$MEDIA_DIR")
out=$(realpath -m "$BACKUP_DIR")
[[ $media != / && "$out/" != "$media/"* ]] || exit 2
mkdir -p "$out"
tmp=$(mktemp -d "$out/.campus.XXXXXXXX")
trap 'rm -rf -- "$tmp"' EXIT
mysqldump --defaults-extra-file="$MYSQL_CNF" --single-transaction --quick --no-tablespaces --set-gtid-purged=OFF --hex-blob --routines --events --triggers "$DB_NAME" | gzip > "$tmp/db.sql.gz"
gzip -t "$tmp/db.sql.gz"
tar -czf "$tmp/media.tar.gz" -C "$media" .
tar -tzf "$tmp/media.tar.gz" >/dev/null
(cd "$tmp" && sha256sum db.sql.gz media.tar.gz > SHA256SUMS && sha256sum -c SHA256SUMS)
target="$out/campus-$(date -u +%Y%m%dT%H%M%SZ)-${tmp##*.}"
mv -T "$tmp" "$target"
trap - EXIT
echo "$target"
