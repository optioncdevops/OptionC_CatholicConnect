import { Expand, Minimize2, Sparkles } from '@app/components/icons/fontAwesome'
import { Badge, DockedPanel, Icon, IconButton } from '@app/components/ui'
import { useDisclosure } from '@app/hooks/useDisclosure'
import { useAIAssistantStatus } from '../hooks/useAIAssistant'
import { AI_ASSISTANT_SUBTITLE } from '../utils/aiAssistantPrompts'
import { AIChatPanel } from './AIChatPanel'

const LABEL = 'AI Assistant'

/**
 * The AI Assistant icon of the top bar. The server decides whether it shows: nothing is drawn until the status call says the assistant is available
 * for the user's diocese or parish, and a failed or refused call draws nothing and shows no message. The icon opens or closes the chat in a docked side panel
 * that sits beside the page, so the page stays usable while the chat is open. The chat (`AIChatPanel`) is built only while the panel is open, so each opening
 * starts on the person's latest conversation. The panel has a slim and a wide size, which the person switches in its header. The router passes the button to the layout (`headerActions`).
 */
export function AIAssistantButton() {
  //#region Hooks
  const { data } = useAIAssistantStatus()
  const panel = useDisclosure()
  const wide = useDisclosure()
  //#endregion

  //#region Render
  if (!data?.isAvailable) return null

  return (
    <>
      <IconButton id="ibtnAIAssistant" label={LABEL} icon={<Icon as={Sparkles} size="md" />} onClick={panel.onToggle} />
      <DockedPanel
        id="pnlAIAssistant"
        open={panel.open}
        onClose={panel.onClose}
        title={LABEL}
        description={AI_ASSISTANT_SUBTITLE}
        icon={<Icon as={Sparkles} size="sm" />}
        badge={<Badge tone="primary">Beta</Badge>}
        headerActions={
          <IconButton
            id="ibtnAIAssistantWidth"
            label={wide.open ? 'Narrow Panel' : 'Widen Panel'}
            size="sm"
            icon={<Icon as={wide.open ? Minimize2 : Expand} size="sm" />}
            onClick={wide.onToggle}
          />
        }
        size={wide.open ? 'lg' : 'md'}
      >
        <AIChatPanel status={data} pageTitle={LABEL} />
      </DockedPanel>
    </>
  )
  //#endregion
}
