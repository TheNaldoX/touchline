import io, unittest
import fetch_photos as f


class PhotoTests(unittest.TestCase):
    def test_license(self):
        for ok in ("CC0", "Public domain", "CC BY 4.0", "CC BY-SA 3.0", "CC BY-SA 4.0", "PD-old"):
            self.assertTrue(f.license_ok(ok), ok)
        for bad in ("", None, "CC BY-NC 4.0", "CC BY-ND 2.0", "CC BY-NC-SA 3.0", "Fair use", "All rights reserved"):
            self.assertFalse(f.license_ok(bad), bad)
        self.assertFalse(f.license_ok("CC BY 4.0", nonfree=True))

    def test_author_and_title(self):
        self.assertEqual(f.clean_author('<a href="x">Jean &amp; Co</a>\t'), "Jean & Co")
        self.assertEqual(f.clean_author(""), "Auteur inconnu")
        self.assertEqual(f.file_title_from_url("http://commons.wikimedia.org/wiki/Special:FilePath/A%20B_c.jpg"), "A B c.jpg")

    def test_boxes(self):
        self.assertEqual(f.square_box(200, 200), (0, 0, 200, 200))
        self.assertEqual(f.square_box(300, 200), (50, 0, 250, 200))
        l, t, r, b = f.square_box(200, 400)
        self.assertEqual((r - l, b - t), (200, 200)); self.assertEqual(t, 30)
        l, t, r, b = f.cover_box(1000, 1000, 16 / 9)
        self.assertEqual(r - l, 1000); self.assertLessEqual(abs((b - t) - 562), 1)

    def test_jpeg(self):
        from PIL import Image
        buf = io.BytesIO(); Image.new("RGB", (300, 400), (10, 20, 30)).save(buf, "PNG")
        d = f.make_jpeg(buf.getvalue(), "p")
        self.assertEqual(Image.open(io.BytesIO(d)).size, (160, 160))
        buf = io.BytesIO(); Image.new("RGB", (900, 700), (10, 20, 30)).save(buf, "PNG")
        self.assertEqual(Image.open(io.BytesIO(f.make_jpeg(buf.getvalue(), "v"))).size, (640, 360))
        buf = io.BytesIO(); Image.new("RGB", (60, 60)).save(buf, "PNG")
        self.assertIsNone(f.make_jpeg(buf.getvalue(), "p"))


if __name__ == "__main__":
    unittest.main()
