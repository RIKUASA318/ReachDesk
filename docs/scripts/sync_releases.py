"""Generate docs/releases.html and sync the latest release pill in docs/index.html."""
from pathlib import Path
import argparse
import html
import json
import os
import re
import urllib.request

REPO = os.environ.get("GITHUB_REPOSITORY", "RIKUASA318/ReachDesk")
DOCS_DIR = Path(__file__).resolve().parents[1]


def fetch_releases(input_path: str | None) -> list[dict]:
    if input_path:
        return json.loads(Path(input_path).read_text(encoding="utf-8"))
    releases: list[dict] = []
    token = os.environ.get("GITHUB_TOKEN") or os.environ.get("GH_TOKEN")
    page = 1
    while True:
        url = f"https://api.github.com/repos/{REPO}/releases?per_page=100&page={page}"
        headers = {
            "Accept": "application/vnd.github+json",
            "User-Agent": "ReachDesk-Pages-Sync",
        }
        if token:
            headers["Authorization"] = f"Bearer {token}"
        req = urllib.request.Request(url, headers=headers)
        with urllib.request.urlopen(req, timeout=30) as resp:
            batch = json.loads(resp.read().decode("utf-8"))
        if not batch:
            break
        releases.extend(batch)
        if len(batch) < 100:
            break
        page += 1
    return releases


def render_inline(text: str) -> str:
    escaped = html.escape(text)
    escaped = re.sub(r"`([^`]+)`", r"<code>\1</code>", escaped)
    escaped = re.sub(r"\*\*([^*]+)\*\*", r"<strong>\1</strong>", escaped)
    return escaped


def render_body(body: str) -> str:
    lines = [line.rstrip() for line in (body or "").splitlines()]
    chunks: list[str] = []
    bullets: list[str] = []

    def flush_bullets() -> None:
        if bullets:
            items = "".join(f"<li>{render_inline(item)}</li>" for item in bullets)
            chunks.append(f"<ul>{items}</ul>")
            bullets.clear()

    for line in lines:
        stripped = line.strip()
        if not stripped:
            flush_bullets()
            continue
        if stripped.startswith(("- ", "* ")):
            bullets.append(stripped[2:].strip())
        else:
            flush_bullets()
            chunks.append(f"<p>{render_inline(stripped)}</p>")
    flush_bullets()
    return "\n        ".join(chunks) if chunks else "<p>常规维护与稳定性更新。</p>"


def extract_version_label(release: dict) -> str:
    name = (release.get("name") or "").strip()
    match = re.search(r"v?([0-9]+\.[0-9]+\.[0-9]+)", name)
    if match:
        return f"v{match.group(1)} 正式版"
    return name or release.get("tag_name") or "最新正式版"


def render_releases_html(releases: list[dict]) -> str:
    visible = [r for r in releases if not r.get("draft")]
    latest_tag = next((r["tag_name"] for r in visible if not r.get("prerelease")), None)

    cards: list[str] = []
    recent_toc: list[str] = []
    for idx, rel in enumerate(visible):
        tag = rel.get("tag_name", "")
        title = rel.get("name") or tag
        published = (rel.get("published_at") or rel.get("created_at") or "")[:10]
        is_latest = tag == latest_tag
        is_pre = bool(rel.get("prerelease"))
        html_url = rel.get("html_url") or f"https://github.com/{REPO}/releases/tag/{tag}"

        if idx < 8:
            recent_toc.append(f'        <li><a href="#{html.escape(tag)}">{html.escape(title)}</a></li>')

        badges = [f'<span class="tag">{html.escape(tag)}</span>']
        if is_latest:
            badges.insert(0, '<span class="tag tag-latest">最新正式版</span>')
        elif is_pre:
            badges.append('<span class="tag tag-pre">测试版</span>')

        assets = {a.get("name"): a.get("browser_download_url") for a in rel.get("assets", [])}
        links: list[str] = []
        installer_url = assets.get("ReachDesk.exe") or assets.get("ReachRemote-Setup.exe")
        if installer_url:
            links.append(f'<a href="{html.escape(installer_url)}">下载 Windows 安装包</a>')
        if "SHA256SUMS.txt" in assets:
            links.append(f'<a href="{html.escape(assets["SHA256SUMS.txt"])}">SHA256 校验值</a>')
        links.append(f'<a href="{html.escape(html_url)}" target="_blank" rel="noopener">GitHub Release 详情</a>')

        cards.append(
            f"""      <article class="release-card" id="{html.escape(tag)}">
        <div class="release-head">
          <div class="release-title">
            <h2>{html.escape(title)}</h2>
            {' '.join(badges)}
          </div>
          <span class="release-date">{html.escape(published)}</span>
        </div>
        <div class="release-body">
          {render_body(rel.get("body", ""))}
        </div>
        <div class="release-links">
          {' '.join(links)}
        </div>
      </article>"""
        )

    return f"""<!doctype html>
<html lang="zh-CN">
<head>
  <meta charset="utf-8">
  <meta name="viewport" content="width=device-width, initial-scale=1">
  <title>更新日志 · Reach 远程</title>
  <meta name="description" content="ReachDesk Windows 客户端全部历史版本与更新日志。">
  <link rel="icon" href="assets/favicon.ico">
  <link rel="stylesheet" href="style.css">
</head>
<body>
  <header class="site-header">
    <div class="container nav-inner">
      <a class="brand" href="index.html">
        <img src="assets/icon.png" alt="Reach 远程">
        <span>Reach 远程</span>
      </a>
      <nav class="nav-links" aria-label="主导航">
        <a class="hide-sm" href="index.html#features">产品功能</a>
        <a href="web-demo/">网页控制（公测）</a>
        <a href="guide.html">连接指南</a>
        <a href="faq.html">常见问题</a>
        <a class="active" href="releases.html">更新日志</a>
        <a class="nav-dl hide-sm" href="https://github.com/{html.escape(REPO)}/releases/latest/download/ReachDesk.exe">下载</a>
      </nav>
    </div>
  </header>

  <section class="doc-top">
    <div class="container">
      <div class="breadcrumb"><a href="index.html">Reach 远程</a><span>/</span><span>更新日志</span></div>
      <h1>更新日志</h1>
      <p>共记录 {len(visible)} 个公开版本，由 GitHub Releases 自动同步生成。</p>
    </div>
  </section>

  <main class="container doc-body">
    <aside class="doc-toc" aria-label="发布记录">
      <h2>近期版本</h2>
      <ul>
{chr(10).join(recent_toc)}
      </ul>
      <p class="toc-note">
        <strong>如何升级客户端</strong><br>
        1.6.3 及以上版本可在「设置 → 关于」点击「检查更新」。<br>
        <a href="guide.html#update">查看升级说明 →</a>
      </p>
    </aside>

    <div class="doc-content">
{chr(10).join(cards)}
    </div>
  </main>

  <footer class="site-footer">
    <div class="container">
      <div class="footer-bottom" style="padding-top: 0;">
        <span>ReachDesk · <a href="index.html">返回首页</a> · <a href="guide.html">连接指南</a> · <a href="faq.html">常见问题</a></span>
        <span><a href="https://github.com/{html.escape(REPO)}/releases" target="_blank" rel="noopener">在 GitHub 查看全部发布</a></span>
      </div>
    </div>
  </footer>
</body>
</html>
"""


def update_index_badge(releases: list[dict]) -> None:
    latest = next((r for r in releases if not r.get("draft") and not r.get("prerelease")), None)
    if not latest:
        return
    label = extract_version_label(latest)
    index_path = DOCS_DIR / "index.html"
    content = index_path.read_text(encoding="utf-8")
    pattern = re.compile(r"<!-- LATEST_BADGE_START -->.*?<!-- LATEST_BADGE_END -->", re.S)
    replacement = (
        "<!-- LATEST_BADGE_START -->\n"
        '          <a class="release-pill" href="releases.html">\n'
        '            <span class="dot" aria-hidden="true"></span>\n'
        f"            <span>{html.escape(label)}</span>\n"
        '            <span class="sep">|</span>\n'
        '            <span class="pill-link">更新日志 →</span>\n'
        "          </a>\n"
        "          <!-- LATEST_BADGE_END -->"
    )
    updated, count = pattern.subn(replacement, content, count=1)
    if count == 1:
        index_path.write_text(updated, encoding="utf-8")


def main() -> None:
    parser = argparse.ArgumentParser()
    parser.add_argument("--input", help="Optional local GitHub releases JSON file")
    args = parser.parse_args()
    releases = fetch_releases(args.input)
    (DOCS_DIR / "releases.html").write_text(render_releases_html(releases), encoding="utf-8")
    update_index_badge(releases)
    print(f"Generated docs/releases.html with {len([r for r in releases if not r.get('draft')])} releases.")


if __name__ == "__main__":
    main()
