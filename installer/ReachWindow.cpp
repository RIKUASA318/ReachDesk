// WixStdBA formats its caption once, before it shows any action-specific page.
// Set the native title on an explicit uninstall, leaving setup and repair alone.
#include <windows.h>
#include <commctrl.h>
#include <msi.h>
#include <BootstrapperEngine.h>
#include <BootstrapperApplication.h>
#include <BAFunctions.h>

static HRESULT WINAPI OnMessage(BA_FUNCTIONS_MESSAGE message, LPVOID args, LPVOID, LPVOID context)
{
    if (message != BA_FUNCTIONS_MESSAGE_ONTHEMELOADED)
        return E_NOTIMPL;

    if (context)
    {
        HWND window = static_cast<BA_FUNCTIONS_ONTHEMELOADED_ARGS*>(args)->hWnd;
        SetWindowTextW(window, static_cast<LPCWSTR>(context));
    }
    return S_OK;
}

extern "C" __declspec(dllexport) HRESULT WINAPI BAFunctionsCreate(
    const BA_FUNCTIONS_CREATE_ARGS* args, BA_FUNCTIONS_CREATE_RESULTS* result)
{
    const auto* engine = args->pBootstrapperCreateArgs;
    result->pfnBAFunctionsProc = OnMessage;
    result->pvBAFunctionsProcContext = nullptr;
    if (engine->pCommand->action == BOOTSTRAPPER_ACTION_UNINSTALL)
    {
        BAENGINE_GETVARIABLENUMERIC_ARGS query = { sizeof(query), L"WixStdBALanguageId" };
        BAENGINE_GETVARIABLENUMERIC_RESULTS language = { sizeof(language) };
        const HRESULT hr = engine->pfnBootstrapperEngineProc(BOOTSTRAPPER_ENGINE_MESSAGE_GETVARIABLENUMERIC,
            &query, &language, engine->pvBootstrapperEngineProcContext);
        if (FAILED(hr)) return hr;
        static wchar_t english[] = L"Uninstall", chinese[] = L"卸载", japanese[] = L"アンインストール";
        result->pvBAFunctionsProcContext = language.llValue == 2052 ? chinese :
            language.llValue == 1041 ? japanese : english;
    }
    return S_OK;
}
