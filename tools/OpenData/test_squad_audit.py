import unittest, audit_squads as a, apply_squad_audit as ap

def m(club, start="", end="", label="X"):
    return {"club": club, "label": label, "start": start, "end": end}

class T(unittest.TestCase):
    game = {"QOM": "om", "QPSG": "psg"}
    def v(self, ms, team="om"):
        return a.verdict({"team": team}, ms, self.game, "2026-12-18", "2025-06-01")[0]
    def test_ok_when_own_club_is_current(self):
        self.assertEqual(self.v([m("QOM", "2024-07-01")]), "ok")
    def test_loan_keeps_parent_current(self):
        self.assertEqual(self.v([m("QOM", "2022-07-01"), m("QX", "2026-08-01")]), "ok")
    def test_moved_to_another_game_club(self):
        self.assertEqual(self.v([m("QOM", "2022-07-01", "2026-08-30"), m("QPSG", "2026-08-30")]), "moved")
    def test_old_conflicting_start_is_not_applied(self):
        self.assertEqual(self.v([m("QPSG", "2019-07-01")]), "conflict")
        self.assertEqual(self.v([m("QOM", "2022-07-01"), m("QPSG", "2026-07-01", "2027-06-30")]), "ok")
    def test_abroad_and_free_and_unknown(self):
        self.assertEqual(self.v([m("QOM", "2022-07-01", "2026-08-30"), m("QZ", "2026-09-01")]), "abroad")
        self.assertEqual(self.v([m("QZ", "2026-09-01")]), "unclear")
        self.assertEqual(self.v([m("QOM", "2022-07-01", "2026-06-30")]), "free")
        self.assertEqual(self.v([]), "unknown")
    def test_future_end_is_still_current(self):
        self.assertEqual(self.v([m("QOM", "2024-07-01", "2027-06-30")]), "ok")
    def test_national_teams_are_dropped(self):
        r = a.parse_bindings([{"pid": {"value": "1"}, "q": {"value": "http://www.wikidata.org/entity/Q1"}, "club": {"value": "http://www.wikidata.org/entity/Q2"}, "clubLabel": {"value": "France national football team"}}])
        self.assertEqual(dict(r), {})
    def test_apply_moves_and_frees_without_touching_loans(self):
        db = {"clubs": [{"id": "om"}, {"id": "psg"}], "initialLoans": [{"player": "3", "parent": "om"}],
              "players": [{"id": "1", "team": "om"}, {"id": "2", "team": "om"}, {"id": "3", "team": "om"}]}
        audit = {"results": [{"id": "1", "team": "om", "verdict": "moved", "target": "psg"}, {"id": "2", "team": "om", "verdict": "free", "target": None},
                             {"id": "3", "team": "om", "verdict": "moved", "target": "psg"}, {"id": "4", "team": "om", "verdict": "abroad", "target": None}]}
        db["players"].append({"id": "4", "team": "om"})
        self.assertEqual(ap.apply(db, audit, "2026-12-18")[:2], (1, 2))
        self.assertEqual([p["team"] for p in db["players"]], ["psg", "free", "om", "free"])
    def test_club_qids_from_current_memberships(self):
        ps = [{"id": str(i), "team": "om"} for i in range(3)]
        ms = {str(i): [a.parse_bindings([])] and [{"club": "QOM", "label": "OM", "start": "2020-01-01", "end": ""}] for i in range(3)}
        self.assertEqual(a.club_qids(ps, ms, "2026-12-18"), {"om": "QOM"})
    def test_query_matches_labels_and_aliases(self):
        q = a.build_query([("5", 'O"Neil', "1990-01-01")])
        self.assertIn("skos:altLabel", q);self.assertIn('"O\\"Neil"@en', q)
if __name__ == "__main__":
    unittest.main()
