"""Extract the StockAnchor implementation and add lightweight lifecycle test doubles."""
from pathlib import Path
here=Path(__file__).resolve().parent
src=(here.parent/'Client/Plugin.cs').read_text(encoding='utf-8-sig')
anchor=src[src.index('    public sealed class StockAnchor'):src.rindex('}')].replace('public sealed class StockAnchor','sealed class StockAnchor')
(here/'Program.cs').write_text((here/'Unity.stub').read_text()+anchor+(here/'Swap.stub').read_text(),encoding='utf-8')
