import { ArrowLeft } from '@app/components/icons/fontAwesome'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { Alert, Button, Icon, PageSpinner, PrintableDocument } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { toImageDataUrl } from '@app/utilities/imageData'
import { useEucharistCertificate } from '../hooks/useEucharists'
import { eucharistFullName, eucharistIdFromState, eucharistIssuedText, eucharistLetterhead, eucharistRegisterReference } from '../utils/eucharistUtils'

const PAGE_TITLE = 'Holy Eucharist Certificate'

/**
 * The holy eucharist certificate (`/eucharist-certificate`, the id in `location.state`; legacy "View Certificate", the RDLC communion certificate): the parish
 * letterhead with its logo, the entry and the signature line of the parish priest, printed by the browser (decision P29). Nothing is stored; the API reads the
 * entry with the scope of the register, so a parishioner prints the own family's certificates only.
 */
export default function EucharistCertificatePage() {
  //#region Hooks
  const navigate = useNavigate()
  const location = useLocation()
  const id = eucharistIdFromState(location.state)
  const certificate = useEucharistCertificate(id)
  //#endregion

  //#region Render
  if (id === undefined) return <Navigate to="/eucharist" replace />
  if (certificate.isLoading) return <PageSpinner />
  if (certificate.error || !certificate.data) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(certificate.error)}</Alert>

  const { entry, parish, issuedOn } = certificate.data

  return (
    <PrintableDocument
      id="docEucharistCertificate"
      printButtonId="btnPrintCertificate"
      actions={<Button id="btnBackToEucharists" variant="outline" startIcon={<Icon as={ArrowLeft} />} onClick={() => { void navigate('/eucharist') }}>Back</Button>}
      title="Certificate Of First Holy Communion"
      letterhead={eucharistLetterhead(certificate.data)}
      logoSrc={toImageDataUrl(parish.logo, parish.logoContentType)}
      logoAlt={parish.parishName}
      intro="This is to certify that, according to the holy eucharist register of this parish, the person named below received the First Holy Communion."
      fields={[
        { id: 'txtCertificateName', label: 'Name', value: eucharistFullName(entry) },
        { id: 'txtCertificateFather', label: 'Father Name', value: entry.fatherName },
        { id: 'txtCertificateMother', label: 'Mother Name', value: entry.motherName },
        { id: 'txtCertificateEucharistDate', label: 'Date Of Holy Eucharist', value: formatDate(entry.eucharistDate) },
        { id: 'txtCertificateReconciliationDate', label: 'Date Of Reconciliation', value: entry.reconciliationDate ? formatDate(entry.reconciliationDate) : undefined },
        { id: 'txtCertificatePlace', label: 'Place Of Holy Eucharist', value: entry.place },
        { id: 'txtCertificateMinister', label: 'Minister', value: entry.ministerName },
        { id: 'txtCertificateCode', label: 'Eucharist Code', value: entry.code },
        { id: 'txtCertificateRegister', label: 'Register', value: eucharistRegisterReference(entry) },
      ]}
      notes={entry.notations}
      notesLabel="Notations"
      issued={eucharistIssuedText(issuedOn)}
      signatures={[{ id: 'txtSignaturePastor', label: 'Parish Priest', name: parish.pastorName ?? undefined, imageSrc: toImageDataUrl(parish.pastorSignature, parish.pastorSignatureContentType), imageAlt: 'Parish Priest Signature' }, { id: 'txtSignatureSeal', label: 'Parish Seal' }]}
    />
  )
  //#endregion
}
