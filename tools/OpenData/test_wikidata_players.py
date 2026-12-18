import unittest, fetch_wikidata_players as f, merge_wikidata_career as m

def b(pid, place="", country="", club="", start=""):
    r = {"pid": {"value": pid}}
    if place: r["placeLabel"] = {"value": place}
    if country: r["countryLabel"] = {"value": country}
    if club: r["clubLabel"] = {"value": club}
    if start: r["start"] = {"value": start + "T00:00:00Z"}
    return r

class T(unittest.TestCase):
    def test_render_orders_clubs_and_skips_national_teams(self):
        people = f.rows_to_blocks([b("9", "Lyon", "France", "AS Monaco", "2014-07-01"), b("9", club="Olympique Lyonnais", start="2010-07-01"),
                                   b("9", club="France national football team", start="2012-01-01"), b("9", club="Lyon U19", start="2008-01-01")])
        lines = f.render(people)
        self.assertEqual(lines, ["P\twd:9", "B\tLyon\tFrance\t", "T\t2014-07-01\tOlympique Lyonnais\tAS Monaco\t0\tTransfer"])
    def test_unmatched_players_are_not_written(self):
        self.assertEqual(f.render(f.rows_to_blocks([b("1")])), [])
    def test_query_quotes_names(self):
        self.assertIn('"O\\"Neil"@en', f.build_query([("5", 'O"Neil', "1990-01-01")]))
    def test_merge_never_replaces_existing_keys(self):
        merged, added = m.merge("P\twd:1\nB\tA\tB\t\nP\t77\n", "P\twd:1\nB\tX\tY\t\nP\twd:2\nB\tC\tD\t\n")
        self.assertEqual(added, 1);self.assertIn("P\twd:2", merged);self.assertNotIn("X\tY", merged)
if __name__ == "__main__":
    unittest.main()
