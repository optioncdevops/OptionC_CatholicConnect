import type { ReactNode } from 'react'
import { Save, X } from '@app/components/icons/fontAwesome'
import { Button, Icon, Modal } from '@app/components/ui'

export interface SettingsFormModalProps {
  id: string
  /** The id of the form inside, so the footer's Save submits it. */
  formId: string
  open: boolean
  title: string
  saving: boolean
  onClose: () => void
  /** `right` makes it a drawer (a longer form). */
  placement?: 'center' | 'right'
  children: ReactNode
}

/** The dialog of a Settings row: the form, then Save and Cancel in the footer (rule F-21). */
export function SettingsFormModal({ id, formId, open, title, saving, onClose, placement = 'center', children }: SettingsFormModalProps) {
  //#region Render
  return (
    <Modal
      id={id}
      open={open}
      onClose={onClose}
      title={title}
      placement={placement}
      size={placement === 'right' ? 'lg' : 'md'}
      footer={(
        <>
          <Button id={`${id}Save`} type="submit" form={formId} startIcon={<Icon as={Save} />} loading={saving}>Save</Button>
          <Button id={`${id}Cancel`} variant="outline" startIcon={<Icon as={X} />} onClick={onClose}>Cancel</Button>
        </>
      )}
    >
      {children}
    </Modal>
  )
  //#endregion
}
