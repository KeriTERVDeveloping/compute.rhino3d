**Git Subtree Guide**

Rövid útmutató arra, hogyan vendorizáljunk egy külső, megőrzött történettel rendelkező repository-t a DAECity repo alá `git subtree` használatával. Példák a `mcneel/compute.rhino3d` (branch: `8.x`) projektre.

- **Miért subtree?**
  - A forrás „valóban” a DAECity repo része lesz (pl. `ThirdParty/compute.rhino3d`), de megőrizzük az upstream commit history-t.
  - Egyszerű CI/clone: nincs `submodule` inicializálás, a fájlok közvetlenül elérhetők.
  - Lehetővé teszi, hogy a DAECity csapat lokálisan fejlesszen, majd változtatásokat visszatoljon a forkba/upstream-be.

- **Előkészület**
  - Győződj meg róla, hogy van hozzáférés az upstream remote-hoz (pl. https://github.com/mcneel/compute.rhino3d.git) vagy van lokális klón útvonal.
  - Döntsd el, hogy a `ThirdParty/compute.rhino3d` mappába szeretnéd importálni.

1) Subtree hozzáadása (egyszeri művelet)

```bash
# a DAECity repo gyökérben
# add a távoli referencia (lokális útvonal is lehet)
git remote add compute-upstream https://github.com/mcneel/compute.rhino3d.git

# fetch-eld le az upstream-et
git fetch compute-upstream

# addoljuk a subtree-öt a ThirdParty alá, a 8.x branchet beolvasva
git subtree add --prefix=ThirdParty/compute.rhino3d compute-upstream 8.x
```

Magyarázat: `--prefix` határozza meg, hova kerül a kód. Nem használunk `--squash`, hogy megmaradjon a teljes history.

2) Frissítés upstream-ről (pull)

```bash
# ha van új commit az upstream 8.x-en
git fetch compute-upstream
git subtree pull --prefix=ThirdParty/compute.rhino3d compute-upstream 8.x
```

3) Változtatások visszatöltése a forkba / upstream-be (push)

Ha a módosításaidat szeretnéd a saját forkodra pusholni, add hozzá a fork remote-ot:

```bash
git remote add compute-fork https://github.com/YourOrg/compute.rhino3d.git

# push a subtree tartalmát a fork egy branch-ébe
git subtree push --prefix=ThirdParty/compute.rhino3d compute-fork feature/your-changes-branch
```

Ezután a forkon nyiss PR-t az `mcneel/compute.rhino3d:8.x` felé.

4) Példa: `AECHash` project frissítése, hogy a vendorizált compute.geometry-t használja

Miután a subtree bekerült `ThirdParty/compute.rhino3d`, frissítsd a `ProjectReference`-eket a DAECity projektekben (példa):

```xml
<ProjectReference Include="..\..\..\..\ThirdParty\compute.rhino3d\src\compute.geometry\compute.geometry.csproj" />
```

5) CI és onboarding
  - A subtree megoldásnál semmi különös CI lépés nem kell: egyszerűen klónozd a DAECity repo-t és a `ThirdParty/compute.rhino3d` mappa benne lesz.
  - Dokumentáld a `ThirdParty` frissítés menetét (ez a fájl jó helyen van) és a lépéseket a fejlesztőknek.

6) Tippek és gyakori hibák
  - Ha a remote URL-t lokális útvonalra állítod (pl. `file:///C:/Users/.../compute.rhino3d`), ellenőrizd, hogy a path megfelelő-e Windows alatt.
  - Ha vissza szeretnél push-olni az upstream-be, általában jobb, ha forkolsz, és a fork remote-ra pusholod a subtree-öt.
  - Ha nagy történeted van és nem akarod duplázni a repo méretét, fontold meg submodule használatát helyette.

7) Rövid workflow példa — kezdőnek
  - Hozz létre feature branchet a DAECity repo-ban: `git checkout -b feature/aechash-compute-fixes`
  - Módosítsd a `ThirdParty/compute.rhino3d` fájljait (pl. patch a `compute.geometry`-ban).
  - Commitold a változásokat a DAECity repo-ban: `git add ThirdParty/compute.rhino3d && git commit -m "Fix compute.geometry bug X"`
  - Push a DAECity feature branchre és nyiss PR-t; ha szeretnéd a változást visszatolni a forkba:

```bash
git subtree push --prefix=ThirdParty/compute.rhino3d compute-fork feature/compute-fix-branch
```

---
Ez a dokumentum célja, hogy kezdők is gyorsan megértsék a `git subtree` használatát a DAECity repo-ban. Ha szeretnéd, hozzáadok egy rövid `ThirdParty/README.md`-et is, és elvégzem a tényleges subtree importot a workspace-ben.
