"""Run with a self-contained test directory (Integration.dll, dependencies, bundle manifest and bundles)."""
from pathlib import Path
import json, shutil, subprocess, sys, tempfile
dotnet, base, db = sys.argv[1:4]
cases = dict(missing='Нет файла', metadata='Нет файла', malformed='Ошибка в bundles.json',
             duplicate='одна запись', key='одна запись', dep='зависимость',
             header='заголовок', short='Размер файла')
for case, message in cases.items():
    both = case in ('metadata','malformed')
    for index,label in enumerate(['K-Classic','BT-21573','MI-SP89M','BT-20151','MP5K 1913','K-MLOK','K-Micro','HKP-40','328LMF','SD Tri-Rail','UTG PRO Ext']):
        if index and both:continue
        with tempfile.TemporaryDirectory() as tmp:
            dst=Path(tmp)/'Проверка мода'
            shutil.copytree(base,dst)
            manifest=dst/'bundles.json'
            data=json.loads(manifest.read_text(encoding='utf-8'))
            entry=data['manifest'][index]
            file=dst/'bundles'/entry['key']
            if case=='missing':file.unlink()
            if case=='metadata':manifest.unlink()
            if case=='malformed':manifest.write_text('{')
            if case=='header':file.write_bytes(bytes(144))
            if case=='short':file.write_bytes(file.read_bytes()[:232])
            if case=='duplicate':data['manifest'].append(entry.copy())
            if case=='key':entry['key']='unused.bundle'
            if case=='dep':entry['dependencyKeys']=[]
            if case in ('duplicate','key','dep'):manifest.write_text(json.dumps(data))
            skip='both' if both else label
            r=subprocess.run([dotnet,str(dst/'Integration.dll'),db,skip],capture_output=True,text=True,encoding='utf-8')
            assert r.returncode==0 and message in r.stdout and 'OK No item' in r.stdout,(case,r.stdout,r.stderr)
            print('PASS',case,skip)
