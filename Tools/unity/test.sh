# Runs Unity tests in batchmode and prints the counts and every failure. From the repo root:
# sh Tools/unity/test.sh NAME EditMode|PlayMode [-testCategory X | -testFilter Y]   results land in _run/NAME.xml and .log
U="/c/Program Files/Unity/Hub/Editor/6000.3.6f1/Editor/Unity.exe"; P="$(pwd -W)"; n=$1; pl=$2; shift 2
mkdir -p _run; "$U" -batchmode -projectPath "$P" -runTests -testPlatform $pl "$@" -testResults "$P/_run/$n.xml" -logFile "$P/_run/$n.log"; echo "exit $?"
echo "compile/shader errors: $(grep -c 'error CS\|Shader error' _run/$n.log)"
python - "_run/$n.xml" <<'P'
import sys,xml.etree.ElementTree as E
r=E.parse(sys.argv[1]).getroot();print({k:r.get(k) for k in('total','passed','failed','skipped')})
for t in r.iter('test-case'):
    if t.get('result')=='Failed': print('FAIL',t.get('fullname'),(t.findtext('failure/message') or '')[:500])
P
