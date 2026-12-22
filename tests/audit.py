import json
from pathlib import Path
audit=json.loads(Path('audit.json').read_text())
for project in audit['projects']:
    for framework in project.get('frameworks',[]):
        for key in ['topLevelPackages','transitivePackages']:
            for package in framework.get(key,[]):
                if package.get('vulnerabilities'):
                    raise SystemExit('Review security advisories for '+package['id'])
