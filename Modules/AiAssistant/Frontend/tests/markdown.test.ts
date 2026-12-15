import assert from 'node:assert/strict'
import test from 'node:test'
import { renderMarkdown } from '../app/utils/markdown.ts'

test('renders common Markdown formatting', () => {
  const html = renderMarkdown('# Heading\n\n**bold**\n\n- first\n- second')
  assert.match(html, /<h1>Heading<\/h1>/)
  assert.match(html, /<strong>bold<\/strong>/)
  assert.match(html, /<li>first<\/li>/)
})

test('does not render HTML, unsafe links, or remote images', () => {
  const html = renderMarkdown(
    '<img src=x onerror=alert(1)>\n\n[bad](javascript:alert(1))\n\n![remote](https://example.com/image.png)'
  )
  assert.doesNotMatch(html, /<img\b/)
  assert.doesNotMatch(html, /href="javascript:/)
  assert.match(html, /&lt;img/)
})
