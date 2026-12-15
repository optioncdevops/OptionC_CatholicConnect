import { useNavigate } from 'react-router-dom'
import { Stack, Text } from '@app/components/layout'
import { RowButton, TertiaryCard } from '@app/components/ui'
import type { AINavigationCard } from '../types/AIAssistant.types'
import { isPortalRoute, navigationPathText } from '../utils/aiAssistantUtils'

export interface AIChatNavigationCardProps {
  /** The message the card belongs to (it makes the ids of the buttons unique). */
  messageKey: string
  card: AINavigationCard
}

/**
 * The pages of the portal menu an answer names, as a card: the menu path from the menu group to the page and a button that opens it, plus the add buttons the role may use. The server builds it from the portal menu catalog
 * and the person's rights, so every button leads to a page the person can open; a click only navigates inside the app (no message is sent, no model is called) and the chat panel stays open. A route that is not a plain
 * path of this app is not drawn.
 */
export function AIChatNavigationCard({ messageKey, card }: AIChatNavigationCardProps) {
  const navigate = useNavigate()
  const pages = card.pages.filter((page) => isPortalRoute(page.route))
  if (pages.length === 0) return null

  //#region Render
  return (
    <TertiaryCard id={`cardAINavigation${messageKey}`} title="Open In The Portal">
      <Stack gap={4}>
        {pages.map((page, pageIndex) => (
          <Stack key={`${page.route}${String(pageIndex)}`} gap={2}>
            <Text size="xs" tone="muted">{navigationPathText(page.path)}</Text>
            <RowButton id={`btnAINavigation${messageKey}P${String(pageIndex + 1)}`} label={page.prefill ? `Open ${page.title}: ${page.prefill.subject}` : `Open ${page.title}`} wrap onClick={() => { void navigate(page.route, page.prefill ? { state: { aiPrefill: page.prefill.values } } : undefined) }} />
            {page.prefill && page.prefill.missing.length > 0 ? <Text size="xs" tone="muted">{`Not filled yet: ${page.prefill.missing.join(', ')}.`}</Text> : null}
            {page.links.filter((link) => isPortalRoute(link.route)).map((link, linkIndex) => (
              <RowButton key={link.route} id={`btnAINavigation${messageKey}P${String(pageIndex + 1)}L${String(linkIndex + 1)}`} label={link.label} wrap onClick={() => { void navigate(link.route) }} />
            ))}
          </Stack>
        ))}
      </Stack>
    </TertiaryCard>
  )
  //#endregion
}
