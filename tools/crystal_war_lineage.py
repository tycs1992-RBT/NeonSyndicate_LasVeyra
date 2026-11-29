"""Crystal War CW1 (Heartshard Siege): the exact new files and the pinned owner edits. Source evidence only.

Owner decisions 2026-11-28 (Tyler, by pasting the CW1 build prompt):
  A. one new SaveData field, CrystalWar, whose block class lives in a new file, and its freeze list entry;
  B. one boot step line in GameRoot.cs and one line in an existing reset hub;
  C. at most six one-line hook calls into older files, only where no event, registration or partial seam exists.
Every new file under Assets is listed in ADDITIONS with the SHA256 of its exact bytes: an unlisted new file, or a
listed file with other bytes, is refused. Every edit to an inherited file is the complete literal transformation in
tools/crystal_war_hooks.json (pinned by HOOKS_SHA256); original_view replays it so the older guards still see the
original bytes, and any extra or partial edit stays visible to them. Not native Unity acceptance."""
import hashlib
import json
import subprocess
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
BASELINE = '9affc809a7a250aae51a123441e9ccde515fc0bd'
HOOKS = Path(__file__).with_name('crystal_war_hooks.json')
HOOKS_SHA256 = 'c888ff85fc5caa5a31dd35ff60f8ae044001109d41493a232f3d8a22d1dca067'
MAX_DECISION_C_HOOKS = 6

# BEGIN ADDITIONS (exact bytes of every new CW1 file under Assets; regenerated only by a reviewed edit)
ADDITIONS = {
    'Assets/NeonSyndicate/Resources/CrystalWar.meta': '61c74a694de034b8dd41a9e7504323afed341a62585fff469cdfa5a1147ecba4',
    'Assets/NeonSyndicate/Resources/CrystalWar/keeps_catalog.json': '93d54c06934c289edf96fd4f629429373c21acdcd6468f28dffb383ba3a46a5d',
    'Assets/NeonSyndicate/Resources/CrystalWar/keeps_catalog.json.meta': 'e4a6af76bf9b6dc5c61b718de53ec0d977950fec0e742062dda1f7255589a138',
    'Assets/NeonSyndicate/Scripts/Editor/CrystalWarProofWindow.cs': '7b55a9211681e2e55489264cfa51d4667c11f1559818f8eead5379e611f08fde',
    'Assets/NeonSyndicate/Scripts/Editor/CrystalWarProofWindow.cs.meta': 'ec81889c627b32bdde0bf634ea2c1317a2652dc8b3b0ad6f92880bfe71eedc21',
    'Assets/NeonSyndicate/Scripts/Runtime/Gameplay/CrystalWar.meta': '97ce4befb741ef3d2cd0a585b7029653be9bafb2a839ce8e32f4f9152f2ab3a8',
    'Assets/NeonSyndicate/Scripts/Runtime/Gameplay/CrystalWar/CrystalWarChoicePanel.cs': 'c2bbf4997f27aadd246549cdb0091f00fccbe69babd20ec4632156f15b913960',
    'Assets/NeonSyndicate/Scripts/Runtime/Gameplay/CrystalWar/CrystalWarChoicePanel.cs.meta': '5f49406dc9eda159ab71ba4cc0f01b7d85be9c2caf68283563d6089f02545f54',
    'Assets/NeonSyndicate/Scripts/Runtime/Gameplay/CrystalWar/CrystalWarProof.cs': 'a023386c8a411ddea9c4792e4508e0c13a32347fce258bac0690bc7bd9c6e881',
    'Assets/NeonSyndicate/Scripts/Runtime/Gameplay/CrystalWar/CrystalWarProof.cs.meta': '191d9c90786dc24c5d168662c1b813a84197395906a8a89599d064e3b0b384f5',
    'Assets/NeonSyndicate/Scripts/Runtime/Gameplay/CrystalWar/CrystalWarSave.cs': '76f3817492ca7a6e272f241280715208d7cb8b803464162a170d896e664e0a3a',
    'Assets/NeonSyndicate/Scripts/Runtime/Gameplay/CrystalWar/CrystalWarSave.cs.meta': 'ce5ada1e2dd72b7a0737ecb875559e0e09a26b3beea254871cf1e3fba8f51fc6',
    'Assets/NeonSyndicate/Scripts/Runtime/Gameplay/CrystalWar/CrystalWarSounds.cs': '58025ebd2927e5bfb68e77b62fc68060cb9187c72aaf9b3b5c62f5e151ea5c95',
    'Assets/NeonSyndicate/Scripts/Runtime/Gameplay/CrystalWar/CrystalWarSounds.cs.meta': 'be73cdec2d46b63d3760338f01e1870262c4a8504dbc0b7add1242ed7f51c2e9',
    'Assets/NeonSyndicate/Scripts/Runtime/Gameplay/CrystalWar/CrystalWarStatics.cs': '4c60443b69ddec8445932c8e0b557fc44fa377aa20d30d98308062b9d140affa',
    'Assets/NeonSyndicate/Scripts/Runtime/Gameplay/CrystalWar/CrystalWarStatics.cs.meta': '256d414e6cc5fb810661ce246dc619c7f4b175ee8829bffa226eddb3902c8136',
    'Assets/NeonSyndicate/Scripts/Runtime/Gameplay/CrystalWar/CrystalWarSystem.Debug.cs': '24b650df2f4bb472d5ace27c684b87850f23a65dcdfc42e8f9e7707dd79f3b4e',
    'Assets/NeonSyndicate/Scripts/Runtime/Gameplay/CrystalWar/CrystalWarSystem.Debug.cs.meta': '29fe9cf4721fe8411b347ad660ca646321216648c8a4941ceb7c2aba98d9780f',
    'Assets/NeonSyndicate/Scripts/Runtime/Gameplay/CrystalWar/CrystalWarSystem.DebugPage.cs': '855ca5186aa6db04d4941723f209def634adf9120749bf087f491ac0d4cf3cfb',
    'Assets/NeonSyndicate/Scripts/Runtime/Gameplay/CrystalWar/CrystalWarSystem.DebugPage.cs.meta': 'c3ff8fdb1077eb524d3a75fb6437ed29ccbddb84de4cb2b9ec0f7a92a54a5889',
    'Assets/NeonSyndicate/Scripts/Runtime/Gameplay/CrystalWar/CrystalWarSystem.Garrison.cs': '4ae2e1905380e32d5e3cf6cc723600ab0cd3f3c3a999670db3c7dc58e30b1817',
    'Assets/NeonSyndicate/Scripts/Runtime/Gameplay/CrystalWar/CrystalWarSystem.Garrison.cs.meta': 'e7091b4f9a5a25b0deed817d6ddee72b9f2d4809b2ba40261bf31d4b76ca4533',
    'Assets/NeonSyndicate/Scripts/Runtime/Gameplay/CrystalWar/CrystalWarSystem.Home.cs': 'bd3cb290cd15701ad797e59cd3c4988b19ba7cc6477ed67d0b0951be5756e8e4',
    'Assets/NeonSyndicate/Scripts/Runtime/Gameplay/CrystalWar/CrystalWarSystem.Home.cs.meta': '71d3e74c043577a5acface72afed79df4fb4e3934353ee7cd7ba695ad5e3d2fd',
    'Assets/NeonSyndicate/Scripts/Runtime/Gameplay/CrystalWar/CrystalWarSystem.Hud.cs': '186396ad558c63420a1f6a0ef6db5b931a735ac77f65f3a12c5441ed2746a098',
    'Assets/NeonSyndicate/Scripts/Runtime/Gameplay/CrystalWar/CrystalWarSystem.Hud.cs.meta': 'ed3d6194c91994732fceb68798a9d3b3cc5b2848db5cafaeb3d44af8f7193c50',
    'Assets/NeonSyndicate/Scripts/Runtime/Gameplay/CrystalWar/CrystalWarSystem.Keeps.cs': '10825ebbd91b6261e2fec81f0b519e179f9b1bbea27ca37e7625411bf3ed6073',
    'Assets/NeonSyndicate/Scripts/Runtime/Gameplay/CrystalWar/CrystalWarSystem.Keeps.cs.meta': '415a6d4a7c1ac131a38b41147047cbe94c57edd997cf6f832a9c684566f3aeee',
    'Assets/NeonSyndicate/Scripts/Runtime/Gameplay/CrystalWar/CrystalWarSystem.Loop.cs': 'e181ca8877a0d719bf04b3a30401cb78f15710743bd324a4d547ed57e8390061',
    'Assets/NeonSyndicate/Scripts/Runtime/Gameplay/CrystalWar/CrystalWarSystem.Loop.cs.meta': '911802b8b6fc92e004dd71102cab5b033fbaad465c6086a4995fb3b2f06c72be',
    'Assets/NeonSyndicate/Scripts/Runtime/Gameplay/CrystalWar/CrystalWarSystem.Outcomes.cs': 'a6509f88121045bdc2525cc83251ac874dbaa7966107b9466185a106ba0cdc2a',
    'Assets/NeonSyndicate/Scripts/Runtime/Gameplay/CrystalWar/CrystalWarSystem.Outcomes.cs.meta': '18bce4f71fae3d74fc55d6cc9c718f27fdd3c0bcd19fffa08024abccad18ef3d',
    'Assets/NeonSyndicate/Scripts/Runtime/Gameplay/CrystalWar/CrystalWarSystem.Page.cs': '4d25214546bd43e275def2a0203205c68ea0c627234715c04e90ffbf4489a211',
    'Assets/NeonSyndicate/Scripts/Runtime/Gameplay/CrystalWar/CrystalWarSystem.Page.cs.meta': '750a5c28c4cede16b7d662dd86c214cacac8fe135271f74b03604caf84e3c943',
    'Assets/NeonSyndicate/Scripts/Runtime/Gameplay/CrystalWar/CrystalWarSystem.Siege.cs': 'eee5753f6985912deadd2bfd64f57c0201bd8bf3f7b37ba587938228611448af',
    'Assets/NeonSyndicate/Scripts/Runtime/Gameplay/CrystalWar/CrystalWarSystem.Siege.cs.meta': '0113cff2a27883e5482bfea39de8752ed918c42c458c8c52678647211b942ded',
    'Assets/NeonSyndicate/Scripts/Runtime/Gameplay/CrystalWar/CrystalWarSystem.Strains.cs': 'dc3a763e5ee53cfd02458e949f12ab37c3d6ba02ffe897fb519c3dc37c2b9fa4',
    'Assets/NeonSyndicate/Scripts/Runtime/Gameplay/CrystalWar/CrystalWarSystem.Strains.cs.meta': 'b9b7be2a7183f5b75c6f67dd61cf44a74f5b1549aeab294394eaf6378150f50b',
    'Assets/NeonSyndicate/Scripts/Runtime/Gameplay/CrystalWar/CrystalWarSystem.Waves.cs': '17c2ed269939d31d397866733a8747e487e192ea2ab59a1eee9067eefbfdd57c',
    'Assets/NeonSyndicate/Scripts/Runtime/Gameplay/CrystalWar/CrystalWarSystem.Waves.cs.meta': 'de3b0e0529a4f298b34e2521edf0dd9d88194a8162e6875a62bfde2bb537ea2c',
    'Assets/NeonSyndicate/Scripts/Runtime/Gameplay/CrystalWar/CrystalWarSystem.cs': '388202f4648b75e4aac57deec6b1b0d329d99ebcc3a65a4a97c05fe224414be5',
    'Assets/NeonSyndicate/Scripts/Runtime/Gameplay/CrystalWar/CrystalWarSystem.cs.meta': 'c229b4d1d1571e4880c0f7b2b9709690b5cc50fa77086ac15aa6903055e0d6fb',
    'Assets/NeonSyndicate/Scripts/Runtime/Gameplay/CrystalWar/HorizonSingularity.cs': '2d9672b19efc83fa4334687d9d2421b676d588784859dca458b5330c15833609',
    'Assets/NeonSyndicate/Scripts/Runtime/Gameplay/CrystalWar/HorizonSingularity.cs.meta': '7b424a27bf9b8a618b17e5a3363d2b9f49e361ee1321b3cbc215d23f078de30a',
    'Assets/NeonSyndicate/Scripts/Runtime/Gameplay/CrystalWar/KeepCatalog.cs': '2c3a05ccdf928a832f39669ddf8646972b5029a649e8528b371631b229c5c8a6',
    'Assets/NeonSyndicate/Scripts/Runtime/Gameplay/CrystalWar/KeepCatalog.cs.meta': '6af778a8c1a1dd63e4810290ce19a047a6c1973a955b484e5f6b455ff15dd442',
    'Assets/NeonSyndicate/Scripts/Runtime/Gameplay/CrystalWar/KeepGarrison.cs': '35dc82eff3fa4ab4112513d886f14aff13ff8a3f769fd81b333ccd80cd42ab25',
    'Assets/NeonSyndicate/Scripts/Runtime/Gameplay/CrystalWar/KeepGarrison.cs.meta': 'bbaecf90d40061585709778f665ff918310d7fbe6363c8c5477796584b55f852',
    'Assets/NeonSyndicate/Scripts/Runtime/Gameplay/CrystalWar/KeepGeometry.cs': '69286e11baab2b0cd020190f87278683e3605f3282c68c7aa56b4bf7d17c6eb0',
    'Assets/NeonSyndicate/Scripts/Runtime/Gameplay/CrystalWar/KeepGeometry.cs.meta': 'f4c88eb7f4c91b18e61b9d4932c3793e767ae7e3150be6b65f34577d06437513',
    'Assets/NeonSyndicate/Scripts/Runtime/Gameplay/CrystalWar/KeepLook.cs': 'cb27c5b63c2cf87db8101a75cad12ccffa25bb201b19e1d62719b6461e87cde5',
    'Assets/NeonSyndicate/Scripts/Runtime/Gameplay/CrystalWar/KeepLook.cs.meta': 'db356f45b6b7d83c97820818b0ec2c4de8200df4e5a0854029a865d2716dcf9d',
    'Assets/NeonSyndicate/Scripts/Runtime/Gameplay/CrystalWar/KeepPlacement.cs': 'f14f8b3258c27e95047eb5c731fb52b4167111df77907056cc817c0dc17fbc89',
    'Assets/NeonSyndicate/Scripts/Runtime/Gameplay/CrystalWar/KeepPlacement.cs.meta': 'a15d2e3ac14c7dce949d6edd376d31194a31c265063e85fb4ddb2cb7896d083d',
    'Assets/NeonSyndicate/Scripts/Runtime/Gameplay/CrystalWar/KeepPlacementRules.cs': 'ec5348eff84590123ea504f5ebc04ffa1ee320f686bc8ef857d8998128b9e397',
    'Assets/NeonSyndicate/Scripts/Runtime/Gameplay/CrystalWar/KeepPlacementRules.cs.meta': 'fbdc01d0afcb4396f37e2143b60b000ec717d36a46cc761165a7f7c019faf38b',
    'Assets/NeonSyndicate/Scripts/Runtime/Gameplay/CrystalWar/KeepView.cs': '73f240d9d02143686751e9c0045c5e5237d567039e7543630f18e9a851e91c2c',
    'Assets/NeonSyndicate/Scripts/Runtime/Gameplay/CrystalWar/KeepView.cs.meta': 'dd973fea8c7d61b77679745a5317baceeb61ee53b2ec12859375c71f342c0244',
    'Assets/NeonSyndicate/Scripts/Runtime/Gameplay/CrystalWar/OnslaughtRules.cs': '16690b8f171bd59532829fb41a5692828754dcf1a472e64d9fb2551522a47b4b',
    'Assets/NeonSyndicate/Scripts/Runtime/Gameplay/CrystalWar/OnslaughtRules.cs.meta': '487a8d8a9413539d540bf86a24e8c83f32c6472a24e5e5dbd92ce0d16674b1f0',
    'Assets/NeonSyndicate/Scripts/Runtime/Gameplay/CrystalWar/SiegeBook.cs': '597335c660f78e1b677c84b59a202ca545c564db73bcc55547df8b25eb12bd70',
    'Assets/NeonSyndicate/Scripts/Runtime/Gameplay/CrystalWar/SiegeBook.cs.meta': '537ff27e59ab8bf986df93206c06ab13c5c40c11a0d1c94f6c90a5ed342baf94',
    'Assets/NeonSyndicate/Scripts/Runtime/Gameplay/CrystalWar/StrainRules.cs': 'a2e95c81250cea2172ff26c5cfd68414dedbb047afd5c53c4cc654a6940d45c7',
    'Assets/NeonSyndicate/Scripts/Runtime/Gameplay/CrystalWar/StrainRules.cs.meta': '529cbaf099e21f2d63bf8d20fcd1d6982fa6c7cf3e0d82842c8ce8861afc21a2',
    'Assets/NeonSyndicate/Scripts/Runtime/Gameplay/CrystalWar/WarClockRules.cs': '242ff554e69aed33b8837c0afec4e550a6332e2071ff12f1e2261c0137dd44ff',
    'Assets/NeonSyndicate/Scripts/Runtime/Gameplay/CrystalWar/WarClockRules.cs.meta': '4889aaa1dda79da853b23befbb910e47a484ff3dad96a93795d6d77df3806a1c',
    'Assets/NeonSyndicate/Scripts/Runtime/Gameplay/CrystalWar/WarOutcomeRules.cs': '513afe2b16117cdc18ee1205d9f45b89ff2426646e6540daa923eefd2fa959c5',
    'Assets/NeonSyndicate/Scripts/Runtime/Gameplay/CrystalWar/WarOutcomeRules.cs.meta': 'f48deb7013d576be7b6b9b748eebad7b1cf83455a2d66f5974756c7fec0a2a59',
    'Assets/NeonSyndicate/Scripts/Runtime/Gameplay/CrystalWar/WarRandom.cs': '2ae8dd75a348cfee354bc3483925526d89a39f1b74b7b36c634648144aca83f6',
    'Assets/NeonSyndicate/Scripts/Runtime/Gameplay/CrystalWar/WarRandom.cs.meta': 'd95a6cbcfdd3728028807aee0eeef1b2454395d296c27fa7a59a1736fd19c948',
    'Assets/NeonSyndicate/Scripts/Runtime/Gameplay/CrystalWar/WarTypes.cs': '2c5b2fdae7fd4b153e89e03c11b4cc2173945485e413710eddcb5769bf68d12e',
    'Assets/NeonSyndicate/Scripts/Runtime/Gameplay/CrystalWar/WarTypes.cs.meta': '38632ef67b07f3ec2a67cde978c4c3807556e6a5144e8d61bb313a64b6a024c4',
    'Assets/NeonSyndicate/Scripts/Runtime/Gameplay/CrystalWar/WardPylon.cs': 'c43b622dff9161a748fffecb3dec5b555e5ff12594d3642e70579d5ca9c456e8',
    'Assets/NeonSyndicate/Scripts/Runtime/Gameplay/CrystalWar/WardPylon.cs.meta': 'd777afac55716d5f22c06cf8544d1e281be56a3262b4f80344ea5a7a0dace711',
    'Assets/NeonSyndicate/Scripts/Runtime/Gameplay/Strongholds/StrongholdSystem.CrystalWar.cs': 'ca631c53d72d5380e82fd1e6bef38cf58a505e1f413ca5df592c228231db3681',
    'Assets/NeonSyndicate/Scripts/Runtime/Gameplay/Strongholds/StrongholdSystem.CrystalWar.cs.meta': '1af6a95488a077cff66b4e6826255d8d71f0f42a48d36a27e1f837545428d2e8',
    'Assets/NeonSyndicate/Tests/EditMode/CrystalWarCatalogDataTests.cs': '277c0d910e62ef3931efdfb8690b1eb92be9ab9ed8a5190ab052a5ed67bc6552',
    'Assets/NeonSyndicate/Tests/EditMode/CrystalWarCatalogDataTests.cs.meta': 'ee649c7dd38395c5370637b5bda9268dd9143eca0d3cc2b85450c3d6ff161836',
    'Assets/NeonSyndicate/Tests/EditMode/CrystalWarCatalogTests.cs': '2fbe47d0108d29b30bc9f519f58da758f295391a0fb1d5ee7bd992b9fc1346b8',
    'Assets/NeonSyndicate/Tests/EditMode/CrystalWarCatalogTests.cs.meta': 'ec24d9a3780a95f62325408b6d59cc316c5734ced4d40449b88864b0737b1a9f',
    'Assets/NeonSyndicate/Tests/EditMode/CrystalWarClockTests.cs': '02551e97d805ccefaad30282c003029e1acc09d7d9ec42ec6d0bd0d009689adb',
    'Assets/NeonSyndicate/Tests/EditMode/CrystalWarClockTests.cs.meta': '74219ebf3348ce55018317d9d678b73ae3802d1e332124e50a90baa33d2e329e',
    'Assets/NeonSyndicate/Tests/EditMode/CrystalWarKeepGeometryTests.cs': '87f1827bdb823ad43b14753da940a43639c614ef0d69b1613c25f4d8a9c8c073',
    'Assets/NeonSyndicate/Tests/EditMode/CrystalWarKeepGeometryTests.cs.meta': 'fa6c4392191ca6515a07b977357594a3b42e0691540f9d998922e27cb8c077d5',
    'Assets/NeonSyndicate/Tests/EditMode/CrystalWarOutcomeTests.cs': 'b25a3c3fcf4d20b19552cda3c8959954b76418cc972bbb11aad2259bcc70f85e',
    'Assets/NeonSyndicate/Tests/EditMode/CrystalWarOutcomeTests.cs.meta': '0de77b88c27589430a7dd7d6dd4a926be0dd74b497a5cbfbdfd0f51d691f2725',
    'Assets/NeonSyndicate/Tests/EditMode/CrystalWarPacingTests.cs': '4f039c3b8393d7cbfe3a8fb6a2bdad7c493dbfca784f38b7a2156b0bb182840a',
    'Assets/NeonSyndicate/Tests/EditMode/CrystalWarPacingTests.cs.meta': '8b7da2d501e4cd929448f5e64a5e5091773e1605e206f578614ead03074b8732',
    'Assets/NeonSyndicate/Tests/EditMode/CrystalWarSaveTests.cs': '880d98f5f10f8a5a82b8a8cebb6876ffc30e7350298f6035bf28fc8d170c1774',
    'Assets/NeonSyndicate/Tests/EditMode/CrystalWarSaveTests.cs.meta': '026e680bd5d166443e619238502e83646d5f870cc6b38e1fd1c16b4d210dc33c',
    'Assets/NeonSyndicate/Tests/EditMode/CrystalWarSiegeBookTests.cs': 'e18c52d5a48ed7bea3b387178284416563c84896c0442fa9fc35a850b2c0b453',
    'Assets/NeonSyndicate/Tests/EditMode/CrystalWarSiegeBookTests.cs.meta': '0d07f1474ba6a685bb554e04b5ed22b0c32c191a941752d14f54256cad1a415c',
    'Assets/NeonSyndicate/Tests/EditMode/CrystalWarStrainTriggerTests.cs': 'be5051b4faa25679ebbd2cdd2d4966941f18ed12fe76a2a12065f72b5fbd2072',
    'Assets/NeonSyndicate/Tests/EditMode/CrystalWarStrainTriggerTests.cs.meta': '1201401cd2c69847b484714254df3d9afa9676ae0bfa5c39d5b24e0ec1f4513e',
}
# END ADDITIONS


def sources():
    """New C# files."""
    return frozenset(p for p in ADDITIONS if p.endswith('.cs'))


def assets():
    """Every new path under Assets (sources, their metadata, data, folders)."""
    return tuple(sorted(ADDITIONS))


def non_sources():
    """New paths under Assets that are not C# files (metadata, data)."""
    return tuple(p for p in sorted(ADDITIONS) if not p.endswith('.cs'))


def load_contract(path=None):
    raw = (Path(path) if path else HOOKS).read_bytes()
    if hashlib.sha256(raw).hexdigest() != HOOKS_SHA256:
        raise ValueError('The reviewed Crystal War hook contract changed without an exact review.')
    data = json.loads(raw)
    if data['baseline'] != BASELINE:
        raise ValueError('Unexpected Crystal War baseline.')
    return data


def replay(before, row):
    """The exact bytes a reviewed edit list makes from the baseline bytes, or None when a literal is not unique."""
    expected = before
    for edit in row['edits']:
        old = edit['before'].encode()
        new = edit['after'].encode()
        if not old or expected.count(old) != 1:
            return None
        expected = expected.replace(old, new, 1)
    return expected


def original_view(root, path, current, contract=None, baseline=BASELINE):
    """The baseline bytes for the complete exact reviewed transformation; any other content is returned unchanged."""
    try:
        data = load_contract() if contract is None else contract
    except (OSError, ValueError):
        return current
    row = data['paths'].get(path)
    if row is None or hashlib.sha256(current).hexdigest() != row['after_sha256']:
        return current
    try:
        before = subprocess.check_output(['git', 'show', baseline + ':' + path], cwd=root, stderr=subprocess.DEVNULL)
    except subprocess.CalledProcessError:
        return current
    if hashlib.sha256(before).hexdigest() != row['before_sha256']:
        return current
    expected = replay(before, row)
    if expected is None or hashlib.sha256(expected).hexdigest() != row['after_sha256'] or expected != current:
        return current
    return before


def original_bytes(root, path):
    """The current file seen through the reviewed Crystal War edits (empty bytes when the file is missing)."""
    file = Path(root) / path
    current = file.read_bytes() if file.is_file() else b''
    return original_view(root, path, current)


def explained(root, path):
    """True for a pinned CW1 addition with its exact bytes, or an inherited file carrying exactly its pinned owner edit."""
    file = Path(root) / path
    digest = ADDITIONS.get(path)
    if digest is not None:
        return file.is_file() and hashlib.sha256(file.read_bytes()).hexdigest() == digest
    try:
        row = load_contract()['paths'].get(path)
    except (OSError, ValueError):
        return False
    if row is None or not file.is_file():
        return False
    current = file.read_bytes()
    return original_view(root, path, current) != current or hashlib.sha256(current).hexdigest() == row['before_sha256']


def unexplained(root, paths):
    """The paths a frozen-tree diff still shows once the exact pinned CW1 additions and owner edits are set aside."""
    return [p for p in paths if p and not explained(root, p)]
