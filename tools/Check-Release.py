"""Pre-publication checks. Operates entirely on project files and test outputs."""
import hashlib
import json
from pathlib import Path
import re
from source_files import listed

root = Path(__file__).resolve().parents[1]


def read(name):
    return (root / name).read_text(encoding='utf-8-sig')


def check(value, label):
    if not value:
        raise ValueError(label)


names = listed(root)
release = read('version.txt').strip()
identity = read('src/ReleaseIdentity.cs')
check(re.fullmatch(r'V2\.\d+\.\d+\.0',release), 'Stable label')
for field, value in (('Release',release), ('Build','2.0.6.0'), ('Channel','Stable')):
    check(field + ' = "' + value + '"' in identity, field)
catalog = (root / 'catalog/local-components.json').read_bytes()
host = read('src/CandidateRuntime.cs')
check(hashlib.sha256(catalog).hexdigest().upper() in host, 'Embedded component catalog pin')
check('DeploymentValidated=false' in host, 'Standalone backend must remain unavailable')
check('LocalChoice.Selected' in read('src/OemSession.cs'), 'Explicit local selection')
check('VerifyInterface()' in read('src/BrowserPanel.cs'), 'Page integrity')
check('LocalEnvironment.Verify()' in read('src/LocalPerformance.cs'), 'Local verification gate')
initials = [r'(?i)[a-z]:[\\/]+users[\\/]+[^\\/\s]+', r'(?i)\b(?:gh[pousr]_[0-9a-z]{20,}|github_pat_[0-9a-z_]{20,})\b',
            r'\bS-1-5-21-(?:[0-9]+-){3}[0-9]+\b', r'(?i)-----BEGIN (?:OPENSSH |RSA |EC )?PRIVATE KEY-----']
removed = re.compile(r'(?i)(?:set|get)_charging_(?:protect|threshold)|is_support_hyper_charging|charging(?:Protect|Threshold)|养护充电|充电上限')
for path in names:
    if path.endswith(('.png','.ico')):
        continue
    text = read(path)
    for pattern in initials:
        check(not re.search(pattern, text),'Review private content in ' + path)
    if path.startswith(('src/','ui/','tests/','packaging/')):
        check(not removed.search(text), 'Removed battery control in ' + path)
    if path.endswith('.md'):
        for url in re.findall(r'(?:\]\(|(?:href|src)=")([^)"\s]+)', text):
            if not url.startswith(('https://', 'http://', '#')):
                target = ((root/path).parent / url.split('#')[0]).resolve()
                check(target.is_relative_to(root) and target.is_file(), 'Broken link in ' + path + ' to ' + url)
for name in ('README','THIRD_PARTY_NOTICES','CHANGELOG','docs/RELEASE_NOTES','docs/INSTALL','docs/BUILD',
             'docs/TEST_REPORT','docs/DEPENDENCIES','docs/CALL_CHAIN','docs/COMPATIBILITY'):
    for ext in ('.md','.zh-CN.md'):
        check(name+ext in names, name+ext)
for checkname in ('NativePolicyChecks','ReplyPolicyChecks','RouteChecks','ShortcutPolicyChecks',
                  'SystemBatteryChecks','NotebookChecks','StateChecks','SourceRelease'):
    check(json.loads(read('build/' + checkname + '.json'))['passed'] is True, checkname)
number = len(json.loads(read('build/NativePolicyChecks.json'))['groupCases'])
check(number==296,'Unexpected factory matrix size')
print('Stable metadata, source paths, paired documents, links and policy suites verified.')
