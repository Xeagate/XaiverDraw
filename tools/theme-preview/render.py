"""Three palette previews of the current standard-body-font homepage."""
from pathlib import Path
import sys
from render_reading import render
out=Path(sys.argv[1]);out.mkdir(parents=True,exist_ok=True)
for name in ("夜月曜紫","深海鈷藍","極光靛青"):
    render(name,850,700,out/f"{name}.png")
