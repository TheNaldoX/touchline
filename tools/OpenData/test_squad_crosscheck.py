import unittest, squad_crosscheck as c

def e(lang, names, stamp="2026-12-01T00:00:00Z", links=()):
    return {"lang": lang, "timestamp": stamp, "players": [{"name": n, "birthDate": b} for n, b in names],
            "seasonLinks": [{"section": "Transferts estivaux", "links": list(links)}]}

def mk(n, b="2000-01-01"):
    return n, b

class T(unittest.TestCase):
    def setUp(self):
        self.db = {"players": [{"id": str(i), "name": "Joueur Numero%d" % i, "team": "om", "birthDate": "2000-01-%02d" % (i + 1)} for i in range(8)]
                   + [{"id": "p", "name": "Facundo Medina", "team": "om", "birthDate": "1999-05-28"}]}
    def squad(self, extra=()):
        return [mk("Joueur Numero%d" % i, "2000-01-%02d" % (i + 1)) for i in range(8)] + list(extra)
    def test_player_absent_from_fresh_list_and_in_transfers_is_removed(self):
        wiki = {"clubs": [e("en", self.squad([mk("Facundo Medina", "1999-05-28")]), "2026-11-28T00:00:00Z"), e("fr", self.squad(), "2026-12-01T00:00:00Z", ["Facundo Medina"])]}
        r = c.crosscheck(self.db, wiki, "2026-12-18")["results"]
        self.assertEqual([(x["name"], x["verdict"]) for x in r], [("Facundo Medina", "free")])
    def test_listed_players_are_kept(self):
        wiki = {"clubs": [e("en", self.squad([mk("Facundo Medina", "1999-05-28")])), e("fr", self.squad([mk("Facundo Medina", "1999-05-28")]))]}
        self.assertEqual(c.crosscheck(self.db, wiki, "2026-12-18")["results"], [])
    def test_one_source_alone_never_removes(self):
        wiki = {"clubs": [e("en", self.squad())]}
        self.assertEqual(c.crosscheck(self.db, wiki, "2026-12-18")["results"], [])
    def test_move_needs_same_surname_and_birthdate(self):
        db = {"players": self.db["players"] + [{"id": "q", "name": "Autre Gars", "team": "psg", "birthDate": "1990-01-01"}]
              + [{"id": "z%d" % i, "name": "Rival Nom%d" % i, "team": "psg", "birthDate": "1995-02-%02d" % (i + 1)} for i in range(8)]}
        psg = [mk("Rival Nom%d" % i, "1995-02-%02d" % (i + 1)) for i in range(8)]
        homonym = {"clubs": [e("en", self.squad([mk("Facundo Medina", "1999-05-28")]), "2026-11-28T00:00:00Z"), e("fr", self.squad(), links=["Facundo Medina"]),
                             e("en", psg + [mk("Facundo Medina", "2001-01-01")]), e("fr", psg)]}
        self.assertEqual(c.crosscheck(db, homonym, "2026-12-18")["results"][0]["verdict"], "free")
        same = {"clubs": [e("en", self.squad([mk("Facundo Medina", "1999-05-28")]), "2026-11-28T00:00:00Z"), e("fr", self.squad(), links=["Facundo Medina"]),
                          e("en", psg + [mk("Facundo Medina", "1999-05-28")]), e("fr", psg)]}
        r = c.crosscheck(db, same, "2026-12-18")["results"][0];self.assertEqual((r["verdict"], r["target"]), ("moved", "psg"))
if __name__ == "__main__":
    unittest.main()
