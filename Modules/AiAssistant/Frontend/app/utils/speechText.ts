export function speechText(text: string): string {
  return text
    .replace(/\p{Regional_Indicator}{2}|[0-9#*]\uFE0F?\u20E3|\p{Extended_Pictographic}(?:\uFE0F|\p{Emoji_Modifier})?(?:\u200D\p{Extended_Pictographic}(?:\uFE0F|\p{Emoji_Modifier})?)*/gu, ' ')
    .replace(/(^|\s)[:;=8][-^']?[)(DPpOo/\\](?=$|\s|[,.!?])/g, '$1')
    .replace(/[ \t]+/g, ' ')
    .trim()
}
