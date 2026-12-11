import type { ReactNode } from 'react'
import { X } from '@app/components/icons/fontAwesome'
import { Fact, Grid, Stack } from '@app/components/layout'
import { Button, Icon, Modal } from '@app/components/ui'

export interface ContentDetailFact {
  id: string
  label: string
  value?: ReactNode
}

export interface ContentDetailBlock {
  id: string
  label: string
  value?: ReactNode
}

interface ContentDetailModalProps {
  id: string
  title: string
  description?: string
  icon: ReactNode
  facts: readonly ContentDetailFact[]
  blocks?: readonly ContentDetailBlock[]
  onClose: () => void
}

/** Read-only details dialog for Prayer Content items (stream/replay links, full readings, novena prayer text, liturgical quotes and details). */
export function ContentDetailModal({ id, title, description, icon, facts, blocks = [], onClose }: ContentDetailModalProps) {
  return (
    <Modal
      id={id}
      open
      onClose={onClose}
      title={title}
      description={description}
      icon={icon}
      size="lg"
      footer={<Button id={`${id}CloseFooter`} variant="outline" startIcon={<Icon as={X} />} onClick={onClose}>Close</Button>}
    >
      <Stack gap={4}>
        <Grid cols={2} gap={4}>
          {facts.map((fact) => (
            <Fact key={fact.id} id={fact.id} label={fact.label} value={fact.value} />
          ))}
        </Grid>
        {blocks.map((block) => (
          <Fact key={block.id} id={block.id} label={block.label} value={block.value} multiline />
        ))}
      </Stack>
    </Modal>
  )
}
