"""Builds HTML so that everything is escaped unless it was itself built here."""
import html

VOID = ("br", "input", "link", "meta")


class Markup(str):
    pass


def escape(value):
    return value if isinstance(value, Markup) else Markup(html.escape(str(value), quote=True))


def join(children):
    out = []
    for child in children:
        if isinstance(child, (list, tuple)):
            out.append(join(child))
        elif child is not None and child is not False:
            out.append(escape(child))
    return Markup("".join(out))


def tag(element, *children, **attributes):
    """`class_` becomes class and `data_copy` data-copy; True is a bare attribute, None and False leave it out."""
    shown = ""
    for key, value in attributes.items():
        if value is None or value is False:
            continue
        key = key.rstrip("_").replace("_", "-")
        shown += f" {key}" if value is True else f' {key}="{html.escape(str(value), quote=True)}"'
    if element in VOID:
        return Markup(f"<{element}{shown}>")
    return Markup(f"<{element}{shown}>{join(children)}</{element}>")
