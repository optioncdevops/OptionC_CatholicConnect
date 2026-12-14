import { Sparkles } from '@app/components/icons/fontAwesome'
import { Icon, PillMenu } from '@app/components/ui'
import type { AIChatModelOption } from '../types/AIAssistant.types'
import { aiChatModelMenuItems, aiChatModelPillText } from '../utils/aiAssistantUtils'

export interface AIChatModelMenuProps {
  /** The models the person may use (the menu adds Auto before them). */
  models: readonly AIChatModelOption[]
  /** The key of the chosen item: `AI_CHAT_AUTO_MODEL` or a model id as text. */
  selectedKey: string
  /** A send is running: the next message has already gone with the model that was chosen. */
  disabled: boolean
  onChoose: (key: string) => void
}

/** The model pill under the message box: it shows the chosen model (or Auto) and opens the list of choices with a line about each. The choice applies to the next message. */
export function AIChatModelMenu({ models, selectedKey, disabled, onChoose }: AIChatModelMenuProps) {
  //#region Render
  return (
    <PillMenu
      id="ddlAIChatModel"
      label="Model"
      icon={<Icon as={Sparkles} size="xs" />}
      value={aiChatModelPillText(models, selectedKey)}
      items={aiChatModelMenuItems(models)}
      selectedKey={selectedKey}
      disabled={disabled}
      onSelect={onChoose}
    />
  )
  //#endregion
}
