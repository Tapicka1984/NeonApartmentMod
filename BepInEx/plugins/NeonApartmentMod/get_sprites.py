import json
import sys
from pathlib import Path

try:
    import UnityPy
    from PIL import Image
except ImportError:
    sys.exit("UnityPy is not installed. Run: python -m pip install UnityPy")

HERE = Path(__file__).resolve().parent
APARTMENT = HERE / "apartment"
WHITE = "GameSprites/Basic/White.png"


def find_game_data():
    starts = [Path(sys.argv[1])] if len(sys.argv) > 1 else [HERE, *HERE.parents]
    for folder in starts:
        for candidate in [folder, *folder.glob("*_Data")]:
            if (candidate / "resources.assets").is_file():
                return candidate
    sys.exit('Game not found. Run: python get_sprites.py "path to the Third Crisis Neon Nights folder"')


def save_sprite(sprite, target):
    image = sprite.image.convert("RGBA")
    rect = sprite.m_Rect
    size = (max(1, round(rect.width)), max(1, round(rect.height)))
    if image.size != size:
        data = sprite.m_RD
        atlas = sprite.m_SpriteAtlas
        if atlas and atlas.path_id:
            key = sprite.m_RenderDataKey
            data = next(v for k, v in atlas.read().m_RenderDataMap if k == key)
        offset = data.textureRectOffset
        canvas = Image.new("RGBA", size)
        canvas.paste(image, (round(offset.x), size[1] - round(offset.y) - image.height))
        image = canvas
    target.parent.mkdir(parents=True, exist_ok=True)
    image.save(target)


def main():
    layout = json.loads((APARTMENT / "layout.json").read_text(encoding="utf-8-sig"))
    wanted = {Path(o["sprite"]).stem: o["sprite"] for o in layout["objects"] if o["sprite"] != WHITE}
    total = len(wanted)

    data = find_game_data()
    print(f"Game data: {data}")

    files = [data / "resources.assets", *sorted(data.glob("sharedassets*.assets"))]
    for file in files:
        if not wanted:
            break
        for obj in UnityPy.load(str(file)).objects:
            if obj.type.name != "Sprite":
                continue
            name = obj.peek_name()
            if name in wanted:
                save_sprite(obj.read(), APARTMENT / wanted.pop(name))
        print(f"{total - len(wanted)}/{total} sprites")

    if wanted:
        print("Missing: " + ", ".join(sorted(wanted)))
        sys.exit(1)

    white = APARTMENT / WHITE
    white.parent.mkdir(parents=True, exist_ok=True)
    Image.new("RGBA", (100, 100), "white").save(white)

    print("Done. You can start the game.")


if __name__ == "__main__":
    main()
