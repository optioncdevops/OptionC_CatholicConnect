import { ExternalLink } from '@app/components/icons/fontAwesome'
import { PortalCard } from '@app/components/portal'
import { useState } from 'react'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { Grid, Show, Stack, Text } from '@app/components/layout'
import { ListRow, ListRows, ResourceLink } from '@app/components/prayer'
import { Alert, Button, FileViewerModal, Skeleton, TextLink, Icon } from '@app/components/ui'
import { SubSection } from '@app/components/workspace'
import { saveFile } from '@app/utilities/fileDownload'
import { intToText } from '@app/utilities/valueConvert'
import { useResourceFile, useResources } from '../../hooks/useResources'
import type { ResourceItem } from '../../types/Resource.types'
import { RESOURCE_TEXT } from '../../utils/resourceUtils'

interface ResourcesSectionProps {
  pageTitle: string
}

/** The Catholic Resources tab, as in the parish prototype: one card with the grid of outside links (each opens in a new tab) and, under a divider, the list From The Parish (an Open link only where an address exists). */
export function ResourcesSection({ pageTitle }: ResourcesSectionProps) {
  //#region Hooks
  const resources = useResources()
  //#endregion

  //#region States
  const [viewing, setViewing] = useState<ResourceItem>()
  const file = useResourceFile(viewing?.id)
  //#endregion

  //#region Render
  const links = resources.data?.links ?? []
  const parish = resources.data?.parishResources ?? []
  const loaded = !resources.isLoading && !resources.error
  return (
    <Stack gap={4}>
      <Show when={resources.error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(resources.error)}</Alert>
      </Show>
      <Show when={resources.isLoading}>
        <Skeleton height="lg" />
      </Show>
      <PortalCard id="cardCatholicResources" icon={<Icon as={ExternalLink} size="md" />} title={RESOURCE_TEXT.linksTitle}>
        <Stack gap={4}>
          <Show when={loaded && links.length === 0}>
            <Text id="txtNoResourceLinks" tone="muted">{RESOURCE_TEXT.noLinks}</Text>
          </Show>
          <Grid cols={3} gap={3}>
            {links.map((item) => (
              <ResourceLink key={item.id} id={`lnkResource${intToText(item.id)}`} title={item.title} description={item.description} href={item.url} onOpen={item.hasFile ? () => { setViewing(item) } : undefined} />
            ))}
          </Grid>
          <SubSection id="secParishResources" title={RESOURCE_TEXT.parishTitle}>
            <Show when={loaded && parish.length === 0}>
              <Text id="txtNoParishResources" tone="muted">{RESOURCE_TEXT.noParishResources}</Text>
            </Show>
            <ListRows>
              {parish.map((item) => (
                <ListRow
                  key={item.id}
                  id={`cardParishResource${intToText(item.id)}`}
                  title={item.title}
                  meta={item.description}
                  aside={item.hasFile
                    ? <Button id={`btnOpenParishResource${intToText(item.id)}`} size="sm" variant="outline" onClick={() => { setViewing(item) }}>Open</Button>
                    : item.url !== '' ? <TextLink id={`lnkOpenParishResource${intToText(item.id)}`} href={item.url} appearance="button">Open</TextLink> : undefined}
                />
              ))}
            </ListRows>
          </SubSection>
        </Stack>
      </PortalCard>
      <FileViewerModal
        id="dlgResourceFile"
        open={viewing !== undefined}
        title={viewing?.title ?? ''}
        file={file.data}
        loading={file.isLoading}
        error={file.error ? errorMessage(file.error) : undefined}
        onClose={() => { setViewing(undefined) }}
        onDownload={viewing && file.data ? () => { saveFile(file.data, viewing.fileName !== '' ? viewing.fileName : viewing.title) } : undefined}
      />
    </Stack>
  )
  //#endregion
}
