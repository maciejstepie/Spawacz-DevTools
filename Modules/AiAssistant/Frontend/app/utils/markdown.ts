import MarkdownIt from 'markdown-it'

const markdown = new MarkdownIt({ html: false, linkify: false }).disable('image')

export function renderMarkdown(text: string): string {
  return markdown.render(text)
}
