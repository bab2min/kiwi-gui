using System;
using System.Runtime.InteropServices;
using System.Text;
using System.IO;
using System.Collections.Generic;

namespace KiwiCS
{
    using CString = IntPtr;
    using KiwiHandle = IntPtr;
    using KiwiBuilderHandle = IntPtr;
    using KiwiResHandle = IntPtr;
    using KiwiWsHandle = IntPtr;
    using KiwiSsHandle = IntPtr;
    using KiwiTypoHandle = IntPtr;
    using KiwiJoinerHandle = IntPtr;
    using KiwiMorphsetHandle = IntPtr;
    using KiwiPretokenizedHandle = IntPtr;
    using KiwiPreparedTypoHandle = IntPtr;
    using KiwiSwtokenizerHandle = IntPtr;
    internal class Utf8String : IDisposable
    {
        IntPtr iPtr;
        public IntPtr IntPtr { get { return iPtr; } }
        public int BufferLength { get { return iBufferSize; } }
        int iBufferSize;
        public Utf8String(string aValue)
        {
            if (aValue == null)
            {
                iPtr = IntPtr.Zero;
            }
            else
            {
                byte[] bytes = Encoding.UTF8.GetBytes(aValue);
                iPtr = Marshal.AllocHGlobal(bytes.Length + 1);
                Marshal.Copy(bytes, 0, iPtr, bytes.Length);
                Marshal.WriteByte(iPtr, bytes.Length, 0);
                iBufferSize = bytes.Length + 1;
            }
        }
        public void Dispose()
        {
            if (iPtr != IntPtr.Zero)
            {
                Marshal.FreeHGlobal(iPtr);
                iPtr = IntPtr.Zero;
            }
        }
    }

    internal class Utf16String : IDisposable
    {
        IntPtr iPtr;
        public IntPtr IntPtr { get { return iPtr; } }
        public int BufferLength { get { return iBufferSize; } }
        int iBufferSize;
        public Utf16String(string aValue)
        {
            if (aValue == null)
            {
                iPtr = IntPtr.Zero;
            }
            else
            {
                byte[] bytes = new UnicodeEncoding().GetBytes(aValue);
                iPtr = Marshal.AllocHGlobal(bytes.Length + 2);
                Marshal.Copy(bytes, 0, iPtr, bytes.Length);
                Marshal.WriteByte(iPtr, bytes.Length, 0);
                Marshal.WriteByte(iPtr, bytes.Length + 1, 0);
                iBufferSize = bytes.Length + 2;
            }
        }
        public void Dispose()
        {
            if (iPtr != IntPtr.Zero)
            {
                Marshal.FreeHGlobal(iPtr);
                iPtr = IntPtr.Zero;
            }
        }
    }

    internal class Utf8StringArray : IDisposable
    {
        
        IntPtr iPtr, bPtr;
        public IntPtr IntPtr { get { return bPtr; } }
        
        public Utf8StringArray(string[] aValue)
        {
            if (aValue == null)
            {
                iPtr = IntPtr.Zero;
            }
            else
            {
                int totalLength = 0;
                byte[][] pool = new byte[aValue.Length][];
                for (int i = 0; i < aValue.Length; i++)
                {
                    pool[i] = Encoding.UTF8.GetBytes(aValue[i]);
                    totalLength += pool[i].Length + 1;
                }
                iPtr = Marshal.AllocHGlobal(totalLength);
                bPtr = Marshal.AllocHGlobal(IntPtr.Size * pool.Length);

                int offset = 0;
                for (int i = 0; i < aValue.Length; i++)
                {
                    Marshal.Copy(pool[i], 0, iPtr + offset, pool[i].Length);
                    Marshal.WriteByte(iPtr, pool[i].Length, 0);
                    Marshal.WriteIntPtr(bPtr, IntPtr.Size * i, iPtr + offset);
                    offset += pool[i].Length + 1;
                }
            }
        }
        public void Dispose()
        {
            if (iPtr != IntPtr.Zero)
            {
                Marshal.FreeHGlobal(iPtr);
                Marshal.FreeHGlobal(bPtr);
                iPtr = IntPtr.Zero;
                bPtr = IntPtr.Zero;
            }
        }
    }
    public class KiwiException : Exception
    {
        public KiwiException()
        {
        }

        public KiwiException(string message) : base(message)
        {
        }

        public KiwiException(string message, Exception inner) : base(message, inner)
        {
        }
    }

    public struct Result
    {
        public Token[] morphs;
        public float prob;
    }

    public struct ExtractedWord
    {
        public string word;
        public float score, posScore;
        public int freq;
    }
    internal class KiwiCAPI
    {
        private const string dll_name = "kiwi.dll";

        public static IntPtr LoadDll(string path)
        {
            var is64 = IntPtr.Size == 8;
            var subfolder = "\\bin_" + (is64 ? "x64\\" : "x86\\");
            return LoadLibrary(path + subfolder + dll_name);
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct TokenInfo
        {
            public uint chrPosition; /* 시작 위치(UTF16 문자 기준) */
            public uint wordPosition; /* 어절 번호(공백 기준)*/
            public uint sentPosition; /* 문장 번호*/
            public uint lineNumber; /* 줄 번호*/
            public ushort length; /* 길이(UTF16 문자 기준) */
            public byte _tag; /* 품사 태그 */
            public byte senseId; /* 의미 번호 */
            public float score; /* 해당 형태소의 언어모델 점수 */
            public float typoCost; /* 오타가 교정된 경우 오타 비용. 그렇지 않은 경우 0 */
            public uint typoFormId; /* 교정 전 오타의 형태에 대한 정보 (typoCost가 0인 경우 의미 없음) */
            public uint pairedToken; /* SSO, SSC 태그에 속하는 형태소의 경우 쌍을 이루는 반대쪽 형태소의 위치(-1인 경우 해당하는 형태소가 없는 것을 뜻함) */
            public uint subSentPosition; /* 인용부호나 괄호로 둘러싸인 하위 문장의 번호. 1부터 시작. 0인 경우 하위 문장이 아님을 뜻함 */
            public ushort dialect; /* 방언 정보 */
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct MorphemeInfo
        {
            public byte tag; /* 품사 태그 */
            public byte senseId; /* 의미 번호 */
            public float userScore; /* 사용자 정의 점수 */
            public uint lmMorphemeId; /* 언어모델 형태소 ID */
            public uint origMorphemeId; /* 원래 형태소 ID */
            public ushort dialect; /* 방언 정보 */
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct SimilarityPair
        {
            public uint id;
            public float score;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct AnalyzeOption
        {
            public int matchOptions; /* KIWI_MATCH_* 열거형 참고 */
            public KiwiMorphsetHandle blocklist; /* 분석 후보 탐색 과정에서 blocklist에 포함된 형태소들은 배제됩니다 */
            public int openEnding; /* 마지막 형태소 다음 문장을 종결하지 않고 열린 상태로 끝낼지를 설정합니다 */
            public int allowedDialects; /* KIWI_DIALECT_* 열거형 참고 */
            public float dialectCost; /* 방언 형태소에 추가되는 비용. 기본값은 3 */
            public KiwiPreparedTypoHandle typoTransformer; /* 분석 시 사용할 오타 교정기. null인 경우 사용하지 않습니다 */
            public float typoThreshold; /* 오타 교정 비용 임계값. 기본값은 2.5 */
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct Config
        {
            public byte integrateAllomorph; /* 이형태 형태소의 통합 여부 */
            public float cutOffThreshold; /* 분석 과정에서 이 값보다 더 크게 차이가 나는 후보들은 제거합니다 */
            public float oovRuleScale; /* 미등재 형태 추출 시 사용하는 기울기 값 */
            public float oovRuleBias; /* 미등재 형태 추출 시 사용하는 편향 값 */
            public float oovChrBias; /* 미등재 형태 추출 시 사용하는 문자 기반 점수의 편향 값 */
            public float oovGlobalWeight; /* 미등재 형태 추출 시 사용하는 전역 빈도 가중치 */
            public float oovLocalWeight; /* 미등재 형태 추출 시 사용하는 국부 빈도 가중치 */
            public float oovGlobalMinFreq; /* 미등재 형태 추출 시 사용하는 전역 최소 빈도 */
            public float spacePenalty; /* 공백 패널티 */
            public float typoCostWeight; /* 오타 비용의 가중치 */
            public uint maxUnkFormSize; /* 미등재 형태의 최대 크기 */
            public uint maxUnkFormSizeFollowedByJClass; /* (조사가 뒤따르는 경우) 미등재 형태의 최대 크기 */
            public uint spaceTolerance; /* 공백 허용치 */
            public float oovCutOffThreshold; /* 미등재 형태 후보 중 이 값보다 더 크게 차이가 나는 후보들은 제거합니다 */
            public float oovTotalSmoothness; /* OovTotalConsistency에서 사용하는 평활화 값 */
        }

        [DllImport("kernel32.dll")]
        private static extern IntPtr LoadLibrary(string dllToLoad);

        [DllImport("kernel32.dll", EntryPoint = "CopyMemory", SetLastError = false)]
        public static extern void CopyMemory(IntPtr dest, IntPtr src, uint count);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        public delegate int CReader(int id, IntPtr buf, IntPtr userData);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        public delegate int CReceiver(int id, IntPtr kiwi_res, IntPtr userData);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        public delegate UIntPtr StreamReadFunc(IntPtr userData, IntPtr buffer, UIntPtr length);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        public delegate long StreamSeekFunc(IntPtr userData, long offset, int whence);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        public delegate void StreamCloseFunc(IntPtr userData);

        [StructLayout(LayoutKind.Sequential)]
        public struct StreamObject
        {
            public StreamReadFunc read;
            public StreamSeekFunc seek;
            public StreamCloseFunc close;
            public IntPtr userData;
        }

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        public delegate StreamObject StreamObjectFactory(CString filename);

        // global functions
        [DllImport(dll_name, CallingConvention = CallingConvention.Cdecl)]
        public static extern CString kiwi_version();

        [DllImport(dll_name, CallingConvention = CallingConvention.Cdecl)]
        public static extern CString kiwi_error();

        [DllImport(dll_name, CallingConvention = CallingConvention.Cdecl)]
        public static extern void kiwi_clear_error();

        [DllImport(dll_name, CallingConvention = CallingConvention.Cdecl)]
        public static extern CString kiwi_get_script_name(byte script);

        // builder functions
        [DllImport(dll_name, CallingConvention = CallingConvention.Cdecl)]
        public static extern KiwiBuilderHandle kiwi_builder_init(CString modelPath, int numThreads, int options, int enabledDialects);

        [DllImport(dll_name, CallingConvention = CallingConvention.Cdecl)]
        public static extern KiwiBuilderHandle kiwi_builder_init_stream(StreamObjectFactory streamObjectFactory, int numThreads, int options, int enabledDialects);

        [DllImport(dll_name, CallingConvention = CallingConvention.Cdecl)]
        public static extern int kiwi_builder_close(KiwiBuilderHandle handle);

        [DllImport(dll_name, CallingConvention = CallingConvention.Cdecl)]
        public static extern int kiwi_builder_add_word(KiwiBuilderHandle handle, CString word, CString pos, float score);

        [DllImport(dll_name, CallingConvention = CallingConvention.Cdecl)]
        public static extern int kiwi_builder_add_alias_word(KiwiBuilderHandle handle, CString alias, CString pos, float score, CString origWord);

        [DllImport(dll_name, CallingConvention = CallingConvention.Cdecl)]
        public static extern int kiwi_builder_add_word_with_def(KiwiBuilderHandle handle, CString word, CString pos, int senseId, int dialect, float score);

        [DllImport(dll_name, CallingConvention = CallingConvention.Cdecl)]
        public static extern int kiwi_builder_add_alias_word_with_def(KiwiBuilderHandle handle, CString alias, CString pos, int senseId, int dialect, float score, CString origWord);

        [DllImport(dll_name, CallingConvention = CallingConvention.Cdecl)]
        public static extern int kiwi_builder_add_pre_analyzed_word(KiwiBuilderHandle handle, CString form, int size, IntPtr analyzedMorphs, IntPtr analyzedPos, float score, IntPtr positions);

        [DllImport(dll_name, CallingConvention = CallingConvention.Cdecl)]
        public static extern int kiwi_builder_add_rule(KiwiBuilderHandle handle, CString pos, IntPtr replacer, IntPtr userData, float score);

        [DllImport(dll_name, CallingConvention = CallingConvention.Cdecl)]
        public static extern int kiwi_builder_load_dict(KiwiBuilderHandle handle, CString dictPath);

        [DllImport(dll_name, CallingConvention = CallingConvention.Cdecl)]
        public static extern KiwiWsHandle kiwi_builder_extract_words_w(KiwiBuilderHandle handle, CReader reader, IntPtr userData, int minCnt, int maxWordLen, float minScore, float posThreshold);

        [DllImport(dll_name, CallingConvention = CallingConvention.Cdecl)]
        public static extern KiwiWsHandle kiwi_builder_extract_add_words_w(KiwiBuilderHandle handle, CReader reader, IntPtr userData, int minCnt, int maxWordLen, float minScore, float posThreshold);

        [DllImport(dll_name, CallingConvention = CallingConvention.Cdecl)]
        public static extern KiwiHandle kiwi_builder_build(KiwiBuilderHandle handle, KiwiTypoHandle typos, float typo_cost_threshold);

        // analyzer initialization functions
        [DllImport(dll_name, CallingConvention = CallingConvention.Cdecl)]
        public static extern KiwiHandle kiwi_init(CString modelPath, int numThreads, int options, int enabledDialects);

        // analyzer functions
        [DllImport(dll_name, CallingConvention = CallingConvention.Cdecl)]
        public static extern void kiwi_set_global_config(KiwiHandle handle, Config config);

        [DllImport(dll_name, CallingConvention = CallingConvention.Cdecl)]
        public static extern Config kiwi_get_global_config(KiwiHandle handle);

        [DllImport(dll_name, CallingConvention = CallingConvention.Cdecl)]
        public static extern int kiwi_get_option(KiwiHandle handle, int option);

        [DllImport(dll_name, CallingConvention = CallingConvention.Cdecl)]
        public static extern void kiwi_set_option(KiwiHandle handle, int option, int value);

        [DllImport(dll_name, CallingConvention = CallingConvention.Cdecl)]
        public static extern float kiwi_get_option_f(KiwiHandle handle, int option);

        [DllImport(dll_name, CallingConvention = CallingConvention.Cdecl)]
        public static extern void kiwi_set_option_f(KiwiHandle handle, int option, float value);

        [DllImport(dll_name, CallingConvention = CallingConvention.Cdecl)]
        public static extern KiwiResHandle kiwi_analyze_w(KiwiHandle handle, IntPtr text, int topN, AnalyzeOption option, KiwiPretokenizedHandle pretokenized);

        [DllImport(dll_name, CallingConvention = CallingConvention.Cdecl)]
        public static extern KiwiResHandle kiwi_analyze(KiwiHandle handle, IntPtr text, int topN, AnalyzeOption option, KiwiPretokenizedHandle pretokenized);

        [DllImport(dll_name, CallingConvention = CallingConvention.Cdecl)]
        public static extern int kiwi_analyze_mw(KiwiHandle handle, CReader reader, CReceiver receiver, IntPtr userData, int topN, AnalyzeOption option);

        [DllImport(dll_name, CallingConvention = CallingConvention.Cdecl)]
        public static extern int kiwi_analyze_m(KiwiHandle handle, CReader reader, CReceiver receiver, IntPtr userData, int topN, AnalyzeOption option);

        [DllImport(dll_name, CallingConvention = CallingConvention.Cdecl)]
        public static extern KiwiSsHandle kiwi_split_into_sents_w(KiwiHandle handle, IntPtr text, int matchOptions, ref KiwiResHandle tokenizedRes);

        [DllImport(dll_name, CallingConvention = CallingConvention.Cdecl)]
        public static extern KiwiSsHandle kiwi_split_into_sents(KiwiHandle handle, IntPtr text, int matchOptions, ref KiwiResHandle tokenizedRes);

        [DllImport(dll_name, CallingConvention = CallingConvention.Cdecl)]
        public static extern KiwiMorphsetHandle kiwi_new_morphset(KiwiHandle handle);

        [DllImport(dll_name, CallingConvention = CallingConvention.Cdecl)]
        public static extern int kiwi_close(KiwiHandle handle);

        // result management functions
        [DllImport(dll_name, CallingConvention = CallingConvention.Cdecl)]
        public static extern int kiwi_res_size(KiwiResHandle result);

        [DllImport(dll_name, CallingConvention = CallingConvention.Cdecl)]
        public static extern float kiwi_res_prob(KiwiResHandle result, int index);

        [DllImport(dll_name, CallingConvention = CallingConvention.Cdecl)]
        public static extern int kiwi_res_word_num(KiwiResHandle result, int index);

        [DllImport(dll_name, CallingConvention = CallingConvention.Cdecl)]
        public static extern IntPtr kiwi_res_form_w(KiwiResHandle result, int index, int num);

        [DllImport(dll_name, CallingConvention = CallingConvention.Cdecl)]
        public static extern IntPtr kiwi_res_tag_w(KiwiResHandle result, int index, int num);

        [DllImport(dll_name, CallingConvention = CallingConvention.Cdecl)]
        public static extern IntPtr kiwi_res_form(KiwiResHandle result, int index, int num);

        [DllImport(dll_name, CallingConvention = CallingConvention.Cdecl)]
        public static extern IntPtr kiwi_res_tag(KiwiResHandle result, int index, int num);

        [DllImport(dll_name, CallingConvention = CallingConvention.Cdecl)]
        public static extern int kiwi_res_position(KiwiResHandle result, int index, int num);

        [DllImport(dll_name, CallingConvention = CallingConvention.Cdecl)]
        public static extern int kiwi_res_length(KiwiResHandle result, int index, int num);

        [DllImport(dll_name, CallingConvention = CallingConvention.Cdecl)]
        public static extern int kiwi_res_word_position(KiwiResHandle result, int index, int num);

        [DllImport(dll_name, CallingConvention = CallingConvention.Cdecl)]
        public static extern int kiwi_res_sent_position(KiwiResHandle result, int index, int num);

        [DllImport(dll_name, CallingConvention = CallingConvention.Cdecl)]
        public static extern float kiwi_res_score(KiwiResHandle result, int index, int num);

        [DllImport(dll_name, CallingConvention = CallingConvention.Cdecl)]
        public static extern float kiwi_res_typo_cost(KiwiResHandle result, int index, int num);

        [DllImport(dll_name, CallingConvention = CallingConvention.Cdecl)]
        public static extern IntPtr kiwi_res_token_info(KiwiResHandle result, int index, int num);

        [DllImport(dll_name, CallingConvention = CallingConvention.Cdecl)]
        public static extern int kiwi_res_morpheme_id(KiwiResHandle result, int index, int num, KiwiHandle kiwiHandle);

        [DllImport(dll_name, CallingConvention = CallingConvention.Cdecl)]
        public static extern int kiwi_res_close(KiwiResHandle result);

        // word management functions
        [DllImport(dll_name, CallingConvention = CallingConvention.Cdecl)]
        public static extern int kiwi_ws_size(KiwiWsHandle result);

        [DllImport(dll_name, CallingConvention = CallingConvention.Cdecl)]
        public static extern IntPtr kiwi_ws_form_w(KiwiWsHandle result, int index);

        [DllImport(dll_name, CallingConvention = CallingConvention.Cdecl)]
        public static extern float kiwi_ws_score(KiwiWsHandle result, int index);

        [DllImport(dll_name, CallingConvention = CallingConvention.Cdecl)]
        public static extern int kiwi_ws_freq(KiwiWsHandle result, int index);

        [DllImport(dll_name, CallingConvention = CallingConvention.Cdecl)]
        public static extern float kiwi_ws_pos_score(KiwiWsHandle result, int index);

        [DllImport(dll_name, CallingConvention = CallingConvention.Cdecl)]
        public static extern int kiwi_ws_close(KiwiWsHandle result);

        // sentence splitting functions
        [DllImport(dll_name, CallingConvention = CallingConvention.Cdecl)]
        public static extern int kiwi_ss_size(KiwiSsHandle result);

        [DllImport(dll_name, CallingConvention = CallingConvention.Cdecl)]
        public static extern int kiwi_ss_begin_position(KiwiSsHandle result, int index);

        [DllImport(dll_name, CallingConvention = CallingConvention.Cdecl)]
        public static extern int kiwi_ss_end_position(KiwiSsHandle result, int index);

        [DllImport(dll_name, CallingConvention = CallingConvention.Cdecl)]
        public static extern int kiwi_ss_close(KiwiSsHandle result);

        // morphset functions
        [DllImport(dll_name, CallingConvention = CallingConvention.Cdecl)]
        public static extern int kiwi_morphset_add(KiwiMorphsetHandle handle, CString form, CString tag);

        [DllImport(dll_name, CallingConvention = CallingConvention.Cdecl)]
        public static extern int kiwi_morphset_add_w(KiwiMorphsetHandle handle, IntPtr form, CString tag);

        [DllImport(dll_name, CallingConvention = CallingConvention.Cdecl)]
        public static extern int kiwi_morphset_close(KiwiMorphsetHandle handle);

        // pretokenized functions
        [DllImport(dll_name, CallingConvention = CallingConvention.Cdecl)]
        public static extern KiwiPretokenizedHandle kiwi_pt_init();

        [DllImport(dll_name, CallingConvention = CallingConvention.Cdecl)]
        public static extern int kiwi_pt_add_span(KiwiPretokenizedHandle handle, int begin, int end);

        [DllImport(dll_name, CallingConvention = CallingConvention.Cdecl)]
        public static extern int kiwi_pt_add_token_to_span(KiwiPretokenizedHandle handle, int spanId, CString form, CString tag, int begin, int end);

        [DllImport(dll_name, CallingConvention = CallingConvention.Cdecl)]
        public static extern int kiwi_pt_add_token_to_span_w(KiwiPretokenizedHandle handle, int spanId, IntPtr form, CString tag, int begin, int end);

        [DllImport(dll_name, CallingConvention = CallingConvention.Cdecl)]
        public static extern int kiwi_pt_close(KiwiPretokenizedHandle handle);

        // swtokenizer functions
        [DllImport(dll_name, CallingConvention = CallingConvention.Cdecl)]
        public static extern KiwiSwtokenizerHandle kiwi_swt_init(CString path, KiwiHandle kiwi);

        [DllImport(dll_name, CallingConvention = CallingConvention.Cdecl)]
        public static extern int kiwi_swt_encode(KiwiSwtokenizerHandle handle, CString text, int textSize, IntPtr tokenIds, int tokenIdsBufSize, IntPtr offsets, int offsetBufSize);

        [DllImport(dll_name, CallingConvention = CallingConvention.Cdecl)]
        public static extern int kiwi_swt_decode(KiwiSwtokenizerHandle handle, IntPtr tokenIds, int tokenSize, IntPtr text, int textBufSize);

        [DllImport(dll_name, CallingConvention = CallingConvention.Cdecl)]
        public static extern int kiwi_swt_close(KiwiSwtokenizerHandle handle);

        // typo transformer functions
        [DllImport(dll_name, CallingConvention = CallingConvention.Cdecl)]
        public static extern KiwiTypoHandle kiwi_typo_init();

        [DllImport(dll_name, CallingConvention = CallingConvention.Cdecl)]
        public static extern KiwiTypoHandle kiwi_typo_get_basic();

        [DllImport(dll_name, CallingConvention = CallingConvention.Cdecl)]
        public static extern KiwiTypoHandle kiwi_typo_get_default(int typoSet);

        [DllImport(dll_name, CallingConvention = CallingConvention.Cdecl)]
        public static extern int kiwi_typo_add(KiwiTypoHandle typo, IntPtr orig, int origSize, IntPtr error, int errorSize, float cost, int condition);

        [DllImport(dll_name, CallingConvention = CallingConvention.Cdecl)]
        public static extern KiwiTypoHandle kiwi_typo_copy(KiwiTypoHandle handle);

        [DllImport(dll_name, CallingConvention = CallingConvention.Cdecl)]
        public static extern int kiwi_typo_update(KiwiTypoHandle handle, KiwiTypoHandle src);

        [DllImport(dll_name, CallingConvention = CallingConvention.Cdecl)]
        public static extern int kiwi_typo_scale_cost(KiwiTypoHandle handle, float scale);

        [DllImport(dll_name, CallingConvention = CallingConvention.Cdecl)]
        public static extern int kiwi_typo_set_continual_typo_cost(KiwiTypoHandle handle, float threshold);

        [DllImport(dll_name, CallingConvention = CallingConvention.Cdecl)]
        public static extern int kiwi_typo_set_lengthening_typo_cost(KiwiTypoHandle handle, float threshold);

        [DllImport(dll_name, CallingConvention = CallingConvention.Cdecl)]
        public static extern int kiwi_typo_close(KiwiTypoHandle typo);

        [DllImport(dll_name, CallingConvention = CallingConvention.Cdecl)]
        public static extern KiwiPreparedTypoHandle kiwi_typo_prepare(KiwiTypoHandle handle);

        [DllImport(dll_name, CallingConvention = CallingConvention.Cdecl)]
        public static extern int kiwi_prepared_typo_close(KiwiPreparedTypoHandle handle);

        [DllImport(dll_name, CallingConvention = CallingConvention.Cdecl)]
        public static extern KiwiJoinerHandle kiwi_new_joiner(KiwiHandle handle, int lmSearch);

        [DllImport(dll_name, CallingConvention = CallingConvention.Cdecl)]
        public static extern int kiwi_joiner_add(KiwiJoinerHandle handle, CString form, CString tag, int option);
        
        [DllImport(dll_name, CallingConvention = CallingConvention.Cdecl)]
        public static extern CString kiwi_joiner_get(KiwiJoinerHandle handle);
        
        [DllImport(dll_name, CallingConvention = CallingConvention.Cdecl)]
        public static extern CString kiwi_joiner_get_w(KiwiJoinerHandle handle);

        [DllImport(dll_name, CallingConvention = CallingConvention.Cdecl)]
        public static extern int kiwi_joiner_close(KiwiJoinerHandle handle);

        // morpheme finding functions
        [DllImport(dll_name, CallingConvention = CallingConvention.Cdecl)]
        public static extern int kiwi_find_morphemes(KiwiHandle handle, CString form, CString tag, int senseId, IntPtr morphIds, int maxCount);

        [DllImport(dll_name, CallingConvention = CallingConvention.Cdecl)]
        public static extern int kiwi_find_morphemes_with_prefix(KiwiHandle handle, CString formPrefix, CString tag, int senseId, IntPtr morphIds, int maxCount);

        [DllImport(dll_name, CallingConvention = CallingConvention.Cdecl)]
        public static extern CString kiwi_tag_to_string(KiwiHandle handle, byte pos_tag);

        [DllImport(dll_name, CallingConvention = CallingConvention.Cdecl)]
        public static extern MorphemeInfo kiwi_get_morpheme_info(KiwiHandle handle, uint morphId);

        [DllImport(dll_name, CallingConvention = CallingConvention.Cdecl)]
        public static extern CString kiwi_get_morpheme_form_w(KiwiHandle handle, uint morphId);

        [DllImport(dll_name, CallingConvention = CallingConvention.Cdecl)]
        public static extern CString kiwi_get_morpheme_form(KiwiHandle handle, uint morphId);

        [DllImport(dll_name, CallingConvention = CallingConvention.Cdecl)]
        public static extern int kiwi_free_morpheme_form(CString form);

        // context and similarity functions
        [DllImport(dll_name, CallingConvention = CallingConvention.Cdecl)]
        public static extern int kiwi_cong_most_similar_words(KiwiHandle handle, uint morphId, IntPtr output, int topN);

        [DllImport(dll_name, CallingConvention = CallingConvention.Cdecl)]
        public static extern float kiwi_cong_similarity(KiwiHandle handle, uint morphId1, uint morphId2);

        [DllImport(dll_name, CallingConvention = CallingConvention.Cdecl)]
        public static extern int kiwi_cong_most_similar_contexts(KiwiHandle handle, uint contextId, IntPtr output, int topN);

        [DllImport(dll_name, CallingConvention = CallingConvention.Cdecl)]
        public static extern float kiwi_cong_context_similarity(KiwiHandle handle, uint contextId1, uint contextId2);

        [DllImport(dll_name, CallingConvention = CallingConvention.Cdecl)]
        public static extern int kiwi_cong_predict_words_from_context(KiwiHandle handle, uint contextId, IntPtr output, int topN);

        [DllImport(dll_name, CallingConvention = CallingConvention.Cdecl)]
        public static extern int kiwi_cong_predict_words_from_context_diff(KiwiHandle handle, uint contextId, uint bgContextId, float weight, IntPtr output, int topN);

        [DllImport(dll_name, CallingConvention = CallingConvention.Cdecl)]
        public static extern uint kiwi_cong_to_context_id(KiwiHandle handle, IntPtr morphIds, int size);

        [DllImport(dll_name, CallingConvention = CallingConvention.Cdecl)]
        public static extern int kiwi_cong_from_context_id(KiwiHandle handle, uint contextId, IntPtr morphIds, int maxSize);

        public static Result[] ToResult(KiwiResHandle kiwiresult)
        {
            int resCount = kiwi_res_size(kiwiresult);
            if (resCount < 0) throw new KiwiException(Marshal.PtrToStringAnsi(kiwi_error()));
            Result[] ret = new Result[resCount];
            for (int i = 0; i < resCount; ++i)
            {
                int num = kiwi_res_word_num(kiwiresult, i);
                ret[i].morphs = new Token[num];
                for (int j = 0; j < num; ++j)
                {
                    ret[i].morphs[j].form = Marshal.PtrToStringUni(kiwi_res_form_w(kiwiresult, i, j));
                    ret[i].morphs[j].tag = Marshal.PtrToStringUni(kiwi_res_tag_w(kiwiresult, i, j));
                    
                    IntPtr tiPtr = kiwi_res_token_info(kiwiresult, i, j);
                    if (tiPtr != IntPtr.Zero)
                    {
                        TokenInfo ti = Marshal.PtrToStructure<TokenInfo>(tiPtr);
                        ret[i].morphs[j].chrPosition = ti.chrPosition;
                        ret[i].morphs[j].wordPosition = ti.wordPosition;
                        ret[i].morphs[j].sentPosition = ti.sentPosition;
                        ret[i].morphs[j].lineNumber = ti.lineNumber;
                        ret[i].morphs[j].length = ti.length;
                        ret[i].morphs[j].senseId = ti.senseId;
                        ret[i].morphs[j].score = ti.score;
                        ret[i].morphs[j].typoCost = ti.typoCost;
                        ret[i].morphs[j].typoFormId = ti.typoFormId;
                        ret[i].morphs[j].pairedToken = ti.pairedToken;
                        ret[i].morphs[j].subSentPosition = ti.subSentPosition;
                        ret[i].morphs[j].dialect = (Dialect)ti.dialect;
                    }
                }
                ret[i].prob = kiwi_res_prob(kiwiresult, i);
            }
            return ret;
        }

        public static ExtractedWord[] ToExtractedWord(KiwiWsHandle kiwiresult)
        {
            int resCount = kiwi_ws_size(kiwiresult);
            if (resCount < 0) throw new KiwiException(Marshal.PtrToStringAnsi(kiwi_error()));
            ExtractedWord[] ret = new ExtractedWord[resCount];
            for (int i = 0; i < resCount; ++i)
            {
                ret[i].word = Marshal.PtrToStringUni(kiwi_ws_form_w(kiwiresult, i));
                ret[i].score = kiwi_ws_score(kiwiresult, i);
                ret[i].posScore = kiwi_ws_pos_score(kiwiresult, i);
                ret[i].freq = kiwi_ws_freq(kiwiresult, i);
            }
            return ret;
        }
    }

    public struct Token
    {
        public string form;
        public string tag;
        public uint chrPosition; /* 시작 위치(UTF16 문자 기준) */
        public uint wordPosition; /* 어절 번호(공백 기준)*/
        public uint sentPosition; /* 문장 번호*/
        public uint lineNumber; /* 줄 번호*/
        public ushort length; /* 길이(UTF16 문자 기준) */
        public byte senseId; /* 의미 번호 */
        public float score; /* 해당 형태소의 언어모델 점수 */
        public float typoCost; /* 오타가 교정된 경우 오타 비용. 그렇지 않은 경우 0 */
        public uint typoFormId; /* 교정 전 오타의 형태에 대한 정보 (typoCost가 0인 경우 의미 없음) */
        public uint pairedToken; /* SSO, SSC 태그에 속하는 형태소의 경우 쌍을 이루는 반대쪽 형태소의 위치(-1인 경우 해당하는 형태소가 없는 것을 뜻함) */
        public uint subSentPosition; /* 인용부호나 괄호로 둘러싸인 하위 문장의 번호. 1부터 시작. 0인 경우 하위 문장이 아님을 뜻함 */
        public Dialect dialect; /* 방언 정보 */
    }

    public struct Morpheme
    {
        public string form;
        public string tag;
        public byte senseId; /* 의미 번호 */
        public float userScore; /* 사용자 정의 점수 */
        public uint lmMorphemeId; /* 언어모델 형태소 ID */
        public uint origMorphemeId; /* 원래 형태소 ID */
        public Dialect dialect; /* 방언 정보 */
    }

    public enum Option
    {
        IntegrateAllomorph = 1 << 0,
        LoadDefaultDict = 1 << 1,
        LoadTypoDict = 1 << 2,
        LoadMultiDict = 1 << 3,
    }

    public enum ModelType
    {
        Default = 0x0000,
        Largest = 0x0100,
        Knlm = 0x0200,
        Sbg = 0x0300,
        Cong = 0x0400,
        CongGlobal = 0x0500,
    }

    public enum Match
    {
        Url = 1 << 0,
        Email = 1 << 1,
        Hashtag = 1 << 2,
        Mention = 1 << 3,
        Serial = 1 << 4,
        Emoji = 1 << 5,

        OovRuleOnly = 0 << 8,
        OovChrModel = 1 << 8,
        OovChrFreqModel = 2 << 8,
        OovChrFreqBranchModel = 3 << 8,
        OovMask = 3 << 8,

        NormalizeCoda = 1 << 16,

        JoinNounPrefix = 1 << 17,
        JoinNounSuffix = 1 << 18,
        JoinVerbSuffix = 1 << 19,
        JoinAdjSuffix = 1 << 20,
        JoinAdvSuffix = 1 << 21,
        JoinVSuffix = JoinVerbSuffix | JoinAdjSuffix,
        JoinAffix = JoinNounPrefix | JoinNounSuffix | JoinVSuffix | JoinAdvSuffix,
        SplitComplex = 1 << 22,
        ZCoda = 1 << 23,
        CompatibleJamo = 1 << 24,
        SplitSaisiot = 1 << 25,
        MergeSaisiot = 1 << 26,
        JoinParticleYo = 1 << 27,
        UseOldSplitter = 1 << 30,

        All = Url | Email | Hashtag | Mention | Serial | Emoji | ZCoda,
        AllWithNormalizing = All | NormalizeCoda,
    }

    public enum Dialect
    {
        Standard = 0,
        Gyeonggi = 1 << 0,
        Chungcheong = 1 << 1,
        Gangwon = 1 << 2,
        Gyeongsang = 1 << 3,
        Jeolla = 1 << 4,
        Jeju = 1 << 5,
        Hwanghae = 1 << 6,
        Hamgyeong = 1 << 7,
        Pyeongan = 1 << 8,
        Archaic = 1 << 9,
        All = Archaic * 2 - 1,
    }

    public class KiwiLoader
    {
        private static IntPtr dllHandle = IntPtr.Zero;
        public static string GetDefaultPath()
        {
            var myPath = new Uri(typeof(KiwiCAPI).Assembly.CodeBase).LocalPath;
            string path = Path.GetDirectoryName(myPath);
            return path;
        }
        public static bool LoadDll(string path = null)
        {
            if (dllHandle != IntPtr.Zero) return true;

            if (path == null)
            {
                path = GetDefaultPath();
            }
            return (dllHandle = KiwiCAPI.LoadDll(path)) != IntPtr.Zero;
        }
    }

    public enum DefaultTypoSet
    {
        WithoutTypo = 0,
        BasicTypoSet = 1,
        ContinualTypoSet = 2,
        BasicTypoSetWithContinual = 3,
        LengtheningTypoSet = 4,
        BasicTypoSetWithContinualAndLengthening = 5,
        Dialect = 6,
    }

    public class TypoTransformer
    {
        private bool readOnly = false;
        public KiwiTypoHandle inst;

        public TypoTransformer()
        {
            inst = KiwiCAPI.kiwi_typo_init();
        }
        public TypoTransformer(DefaultTypoSet defaultTypoSet)
        {
            readOnly = true;
            inst = KiwiCAPI.kiwi_typo_get_default((int)defaultTypoSet);
        }

        public int Add(string[] orig, string[] error, float cost, int condition)
        {
            if (readOnly)
            {
                throw new InvalidOperationException("default typo object cannot be modified!");
            }
            using (var origArray = new Utf8StringArray(orig))
            using (var errorArray = new Utf8StringArray(error))
            {
                return KiwiCAPI.kiwi_typo_add(inst, origArray.IntPtr, orig.Length, errorArray.IntPtr, error.Length, cost, condition);
            }
        }

        public PreparedTypoTransformer Prepare()
        {
            KiwiPreparedTypoHandle h = KiwiCAPI.kiwi_typo_prepare(inst);
            if (h == IntPtr.Zero) throw new KiwiException(Marshal.PtrToStringAnsi(KiwiCAPI.kiwi_error()));
            return new PreparedTypoTransformer(h);
        }

        ~TypoTransformer()
        {
            if (inst != null && !readOnly)
            {
                KiwiCAPI.kiwi_typo_close(inst);
            }
        }
    }

    public class PreparedTypoTransformer : IDisposable
    {
        internal KiwiPreparedTypoHandle inst;
        private bool disposed = false;

        internal PreparedTypoTransformer(KiwiPreparedTypoHandle handle)
        {
            inst = handle;
        }

        public void Dispose()
        {
            if (!disposed && inst != IntPtr.Zero)
            {
                KiwiCAPI.kiwi_prepared_typo_close(inst);
                inst = IntPtr.Zero;
                disposed = true;
            }
        }

        ~PreparedTypoTransformer()
        {
            Dispose();
        }
    }

    public class KiwiBuilder
    {
        public delegate string Reader(int id);

        private KiwiBuilderHandle inst;
        private Reader reader;
        private Tuple<int, string> readItem;

        static KiwiBuilder()
        {
            if (KiwiLoader.LoadDll()) return;
            if (KiwiLoader.LoadDll(KiwiLoader.GetDefaultPath() + "\\..")) return;
            if (KiwiLoader.LoadDll(KiwiLoader.GetDefaultPath() + "\\..\\..")) return;
        }

        private static KiwiCAPI.CReader readerInst = (int id, IntPtr buf, IntPtr userData) =>
        {
            GCHandle handle = (GCHandle)userData;
            KiwiBuilder ki = handle.Target as KiwiBuilder;
            if (ki.readItem?.Item1 != id)
            {
                ki.readItem = new Tuple<int, string>(id, ki.reader(id));
            }
            if (buf == IntPtr.Zero)
            {
                return ki.readItem.Item2?.Length ?? 0;
            }
            using (var textStr = new Utf16String(ki.readItem.Item2))
            {
                KiwiCAPI.CopyMemory(buf, textStr.IntPtr, (uint)ki.readItem.Item2.Length * 2);
            }
            return 0;
        };

        public KiwiBuilder(string modelPath, 
            int numThreads = 0, 
            Option options = Option.LoadDefaultDict | Option.LoadTypoDict | Option.LoadMultiDict | Option.IntegrateAllomorph, 
            ModelType modelType = ModelType.Default,
            Dialect enabledDialects = Dialect.Standard)
        {
            using (var pathStr = new Utf8String(modelPath))
            {
                inst = KiwiCAPI.kiwi_builder_init(pathStr.IntPtr, numThreads, (int)options | (int)modelType, (int)enabledDialects);
                if (inst == IntPtr.Zero) throw new KiwiException(Marshal.PtrToStringAnsi(KiwiCAPI.kiwi_error()));
            }
        }

        public abstract class Stream
        {
            public abstract UIntPtr Read(IntPtr buffer, UIntPtr length);
            public abstract long Seek(long offset, int whence);
            public abstract void Close();

        }

        public delegate Stream StreamObjectFactory(string filename);

        public KiwiBuilder(StreamObjectFactory streamObjectFactory, 
            int numThreads = 0, 
            Option options = Option.LoadDefaultDict | Option.LoadTypoDict | Option.LoadMultiDict | Option.IntegrateAllomorph, 
            ModelType modelType = ModelType.Default,
            Dialect enabledDialects = Dialect.Standard)
        {
            KiwiCAPI.StreamObjectFactory streamFactoryDelegate = (CString filename) =>
            {
                string fn = Marshal.PtrToStringAnsi(filename);
                var stream = streamObjectFactory(fn);

                // convert to C API delegates
                KiwiCAPI.StreamReadFunc readFunc = (IntPtr userData, IntPtr buffer, UIntPtr length) =>
                {
                    GCHandle handle = (GCHandle)userData;
                    Stream strm = handle.Target as Stream;
                    return strm.Read(buffer, length);
                };
                KiwiCAPI.StreamSeekFunc seekFunc = (IntPtr userData, long offset, int whence) =>
                {
                    GCHandle handle = (GCHandle)userData;
                    Stream strm = handle.Target as Stream;
                    return strm.Seek(offset, whence);
                };
                KiwiCAPI.StreamCloseFunc closeFunc = (IntPtr userData) =>
                {
                    GCHandle handle = (GCHandle)userData;
                    Stream strm = handle.Target as Stream;
                    strm.Close();
                    handle.Free();
                };
                GCHandle streamHandle = GCHandle.Alloc(stream);
                KiwiCAPI.StreamObject so = new KiwiCAPI.StreamObject()
                {
                    read = readFunc,
                    seek = seekFunc,
                    close = closeFunc,
                    userData = (IntPtr)streamHandle,
                };
                return so;
            };
            inst = KiwiCAPI.kiwi_builder_init_stream(streamFactoryDelegate, numThreads, (int)options | (int)modelType, (int)enabledDialects);
            if (inst == IntPtr.Zero) throw new KiwiException(Marshal.PtrToStringAnsi(KiwiCAPI.kiwi_error()));
        }
        public int AddWord(string word, string pos, float score)
        {
            using (var wordStr = new Utf8String(word))
            using (var posStr = new Utf8String(pos))
            {
                int ret = KiwiCAPI.kiwi_builder_add_word(inst, wordStr.IntPtr, posStr.IntPtr, score);
                if (ret < 0) throw new KiwiException(Marshal.PtrToStringAnsi(KiwiCAPI.kiwi_error()));
                return ret;
            }
        }

        public int LoadDictionary(string dictPath)
        {
            using (var pathStr = new Utf8String(dictPath))
            {
                int ret = KiwiCAPI.kiwi_builder_load_dict(inst, pathStr.IntPtr);
                if (ret < 0) throw new KiwiException(Marshal.PtrToStringAnsi(KiwiCAPI.kiwi_error()));
                return ret;
            }
        }
        public ExtractedWord[] ExtractWords(Reader reader, int minCnt = 5, int maxWordLen = 10, float minScore = 0.1f, float posThreshold = -3)
        {
            GCHandle handle = GCHandle.Alloc(this);
            this.reader = reader;
            readItem = null;
            KiwiWsHandle ret = KiwiCAPI.kiwi_builder_extract_words_w(inst, readerInst, (IntPtr)handle, minCnt, maxWordLen, minScore, posThreshold);
            handle.Free();
            if (inst == IntPtr.Zero) throw new KiwiException(Marshal.PtrToStringAnsi(KiwiCAPI.kiwi_error()));
            ExtractedWord[] words = KiwiCAPI.ToExtractedWord(ret);
            KiwiCAPI.kiwi_ws_close(ret);
            return words;
        }
        public ExtractedWord[] ExtractAddWords(Reader reader, int minCnt = 5, int maxWordLen = 10, float minScore = 0.1f, float posThreshold = -3)
        {
            GCHandle handle = GCHandle.Alloc(this);
            this.reader = reader;
            readItem = null;
            KiwiWsHandle ret = KiwiCAPI.kiwi_builder_extract_add_words_w(inst, readerInst, (IntPtr)handle, minCnt, maxWordLen, minScore, posThreshold);
            handle.Free();
            if (inst == IntPtr.Zero) throw new KiwiException(Marshal.PtrToStringAnsi(KiwiCAPI.kiwi_error()));
            ExtractedWord[] words = KiwiCAPI.ToExtractedWord(ret);
            KiwiCAPI.kiwi_ws_close(ret);
            return words;
        }

        public Kiwi Build()
        {
            KiwiHandle ret = KiwiCAPI.kiwi_builder_build(inst, (IntPtr)null, 0);
            if (ret == IntPtr.Zero) throw new KiwiException(Marshal.PtrToStringAnsi(KiwiCAPI.kiwi_error()));
            return new Kiwi(ret);
        }

        public Kiwi Build(TypoTransformer typo, float typoCostThreshold = 2.5f)
        {
            KiwiHandle ret = KiwiCAPI.kiwi_builder_build(inst, typo.inst, typoCostThreshold);
            if (ret == IntPtr.Zero) throw new KiwiException(Marshal.PtrToStringAnsi(KiwiCAPI.kiwi_error()));
            return new Kiwi(ret);
        }

        ~KiwiBuilder()
        {
            if (inst != IntPtr.Zero)
            {
                if (KiwiCAPI.kiwi_builder_close(inst) < 0) throw new KiwiException(Marshal.PtrToStringAnsi(KiwiCAPI.kiwi_error()));
            }
        }
    }

    public class KiwiJoiner
    {
        private KiwiJoinerHandle inst;

        public KiwiJoiner(KiwiJoinerHandle _inst)
        {
            inst = _inst;
        }

        public string Get()
        {
            return Marshal.PtrToStringUni(KiwiCAPI.kiwi_joiner_get_w(inst));
        }

        public void Add(string form, string tag, int option = 1)
        {
            using (var formStr = new Utf8String(form))
            using (var tagStr = new Utf8String(tag))
            {
                if (KiwiCAPI.kiwi_joiner_add(inst, formStr.IntPtr, tagStr.IntPtr, option) < 0) 
                    throw new KiwiException(Marshal.PtrToStringAnsi(KiwiCAPI.kiwi_error()));
            }
        }

        ~KiwiJoiner()
        {
            if (inst != IntPtr.Zero)
            {
                if (KiwiCAPI.kiwi_joiner_close(inst) < 0) throw new KiwiException(Marshal.PtrToStringAnsi(KiwiCAPI.kiwi_error()));
            }
        }
    }
    public class Kiwi
    {
        public delegate string Reader(int id);
        public delegate int Receiver(int id, Result[] res);

        private KiwiHandle inst;
        private Reader reader;
        private Receiver receiver;
        private Tuple<int, string> readItem;

        static Kiwi()
        {
            if (KiwiLoader.LoadDll()) return;
            if (KiwiLoader.LoadDll(KiwiLoader.GetDefaultPath() + "\\..")) return;
            if (KiwiLoader.LoadDll(KiwiLoader.GetDefaultPath() + "\\..\\..")) return;
        }

        private static KiwiCAPI.CReader readerInst = (int id, IntPtr buf, IntPtr userData) =>
        {
            GCHandle handle = (GCHandle)userData;
            Kiwi ki = handle.Target as Kiwi;
            if (ki.readItem?.Item1 != id)
            {
                ki.readItem = new Tuple<int, string>(id, ki.reader(id));
            }
            if (buf == IntPtr.Zero)
            {
                return ki.readItem.Item2?.Length ?? 0;
            }
            using (var textStr = new Utf16String(ki.readItem.Item2))
            {
                KiwiCAPI.CopyMemory(buf, textStr.IntPtr, (uint)ki.readItem.Item2.Length * 2);
            }
            return 0;
        };

        private static KiwiCAPI.CReceiver receiverInst = (int id, KiwiResHandle kiwi_res, IntPtr userData) =>
        {
            GCHandle handle = (GCHandle)userData;
            Kiwi ki = handle.Target as Kiwi;
            return ki.receiver(id, KiwiCAPI.ToResult(kiwi_res));
        };
        public Kiwi(KiwiHandle _inst)
        {
            inst = _inst;
        }

        public static string Version()
        {
            return Marshal.PtrToStringAnsi(KiwiCAPI.kiwi_version());
        }

        public Result[] Analyze(string text, int topN = 1, Match matchOptions = Match.All | Match.OovChrModel, Dialect allowedDialects = Dialect.Standard, float dialectCost = 3.0f, PreparedTypoTransformer typoTransformer = null, float typoThreshold = 2.5f)
        {
            KiwiCAPI.AnalyzeOption option = new KiwiCAPI.AnalyzeOption
            {
                matchOptions = (int)matchOptions,
                blocklist = IntPtr.Zero,
                openEnding = 0,
                allowedDialects = (int)allowedDialects,
                dialectCost = dialectCost,
                typoTransformer = typoTransformer?.inst ?? IntPtr.Zero,
                typoThreshold = typoThreshold
            };
            using (var textStr = new Utf16String(text))
            {
                KiwiResHandle res = KiwiCAPI.kiwi_analyze_w(inst, textStr.IntPtr, topN, option, IntPtr.Zero);
                if (res == IntPtr.Zero) throw new KiwiException(Marshal.PtrToStringAnsi(KiwiCAPI.kiwi_error()));
                Result[] ret = KiwiCAPI.ToResult(res);
                KiwiCAPI.kiwi_res_close(res);
                return ret;
            }
        }

        public void AnalyzeMulti(Reader reader, Receiver receiver, int topN = 1, Match matchOptions = Match.All | Match.OovChrModel, Dialect allowedDialects = Dialect.Standard, float dialectCost = 3.0f, PreparedTypoTransformer typoTransformer = null, float typoThreshold = 2.5f)
        {
            GCHandle handle = GCHandle.Alloc(this);
            this.reader = reader;
            this.receiver = receiver;
            readItem = null;
            KiwiCAPI.AnalyzeOption option = new KiwiCAPI.AnalyzeOption
            {
                matchOptions = (int)matchOptions,
                blocklist = IntPtr.Zero,
                openEnding = 0,
                allowedDialects = (int)allowedDialects,
                dialectCost = dialectCost,
                typoTransformer = typoTransformer?.inst ?? IntPtr.Zero,
                typoThreshold = typoThreshold
            };
            int ret = KiwiCAPI.kiwi_analyze_mw(inst, readerInst, receiverInst, (IntPtr)handle, topN, option);
            handle.Free();
            if (ret < 0) throw new KiwiException(Marshal.PtrToStringAnsi(KiwiCAPI.kiwi_error()));
        }

        public KiwiJoiner NewJoiner(bool lmSearch = true)
        {
            var h = KiwiCAPI.kiwi_new_joiner(inst, lmSearch ? 1 : 0);
            if (h == IntPtr.Zero) throw new KiwiException(Marshal.PtrToStringAnsi(KiwiCAPI.kiwi_error()));
            return new KiwiJoiner(h);
        }

        public bool IntegrateAllomorph
        {
            get { return KiwiCAPI.kiwi_get_global_config(inst).integrateAllomorph != 0; }
            set
            {
                var config = KiwiCAPI.kiwi_get_global_config(inst);
                config.integrateAllomorph = (byte)(value ? 1 : 0);
                KiwiCAPI.kiwi_set_global_config(inst, config);
            }
        }

        public int MaxUnkFormSize
        {
            get { return (int)KiwiCAPI.kiwi_get_global_config(inst).maxUnkFormSize; }
            set
            {
                var config = KiwiCAPI.kiwi_get_global_config(inst);
                config.maxUnkFormSize = (uint)value;
                KiwiCAPI.kiwi_set_global_config(inst, config);
            }
        }

        public int SpaceTolerance
        {
            get { return (int)KiwiCAPI.kiwi_get_global_config(inst).spaceTolerance; }
            set
            {
                var config = KiwiCAPI.kiwi_get_global_config(inst);
                config.spaceTolerance = (uint)value;
                KiwiCAPI.kiwi_set_global_config(inst, config);
            }
        }

        public float CutOffThreshold
        {
            get { return KiwiCAPI.kiwi_get_global_config(inst).cutOffThreshold; }
            set
            {
                var config = KiwiCAPI.kiwi_get_global_config(inst);
                config.cutOffThreshold = value;
                KiwiCAPI.kiwi_set_global_config(inst, config);
            }
        }

        public float OovRuleScale
        {
            get { return KiwiCAPI.kiwi_get_global_config(inst).oovRuleScale; }
            set
            {
                var config = KiwiCAPI.kiwi_get_global_config(inst);
                config.oovRuleScale = value;
                KiwiCAPI.kiwi_set_global_config(inst, config);
            }
        }

        public float OovRuleBias
        {
            get { return KiwiCAPI.kiwi_get_global_config(inst).oovRuleBias; }
            set
            {
                var config = KiwiCAPI.kiwi_get_global_config(inst);
                config.oovRuleBias = value;
                KiwiCAPI.kiwi_set_global_config(inst, config);
            }
        }

        public float SpacePenalty
        {
            get { return KiwiCAPI.kiwi_get_global_config(inst).spacePenalty; }
            set
            {
                var config = KiwiCAPI.kiwi_get_global_config(inst);
                config.spacePenalty = value;
                KiwiCAPI.kiwi_set_global_config(inst, config);
            }
        }

        public float TypoCostWeight
        {
            get { return KiwiCAPI.kiwi_get_global_config(inst).typoCostWeight; }
            set
            {
                var config = KiwiCAPI.kiwi_get_global_config(inst);
                config.typoCostWeight = value;
                KiwiCAPI.kiwi_set_global_config(inst, config);
            }
        }

        /// <summary>
        /// 모델 사전에서 조건에 맞는 형태소를 찾아 그 ID를 반환합니다.
        /// </summary>
        /// <param name="form">형태소 형태 (null일 경우 모든 형태)</param>
        /// <param name="tag">품사 태그 (null일 경우 모든 품사)</param>
        /// <param name="senseId">의미 번호 (-1일 경우 모든 의미)</param>
        /// <param name="maxCount">반환할 최대 개수</param>
        /// <returns>찾은 형태소 ID 배열</returns>
        public uint[] FindMorphemes(string form = null, string tag = null, int senseId = -1, int maxCount = 100)
        {
            IntPtr ptr = Marshal.AllocHGlobal(sizeof(uint) * maxCount);
            try
            {
                using (var formStr = new Utf8String(form))
                using (var tagStr = new Utf8String(tag))
                {
                    int count = KiwiCAPI.kiwi_find_morphemes(inst, formStr.IntPtr, tagStr.IntPtr, senseId, ptr, maxCount);
                    if (count < 0) throw new KiwiException(Marshal.PtrToStringAnsi(KiwiCAPI.kiwi_error()));

                    uint[] result = new uint[count];
                    for (int i = 0; i < count; i++)
                    {
                        result[i] = (uint)Marshal.ReadInt32(ptr, i * sizeof(uint));
                    }
                    return result;
                }
            }
            finally
            {
                Marshal.FreeHGlobal(ptr);
            }
        }

        /// <summary>
        /// 모델 사전에서 특정 접두사로 시작하는 형태소를 찾아 그 ID를 반환합니다.
        /// </summary>
        /// <param name="formPrefix">형태소 형태 접두사</param>
        /// <param name="tag">품사 태그 (null일 경우 모든 품사)</param>
        /// <param name="senseId">의미 번호 (-1일 경우 모든 의미)</param>
        /// <param name="maxCount">반환할 최대 개수</param>
        /// <returns>찾은 형태소 ID 배열</returns>
        public uint[] FindMorphemesWithPrefix(string formPrefix, string tag = null, int senseId = -1, int maxCount = 100)
        {
            IntPtr ptr = Marshal.AllocHGlobal(sizeof(uint) * maxCount);
            try
            {
                using (var formStr = new Utf8String(formPrefix))
                using (var tagStr = new Utf8String(tag))
                {
                    int count = KiwiCAPI.kiwi_find_morphemes_with_prefix(inst, formStr.IntPtr, tagStr.IntPtr, senseId, ptr, maxCount);
                    if (count < 0) throw new KiwiException(Marshal.PtrToStringAnsi(KiwiCAPI.kiwi_error()));

                    uint[] result = new uint[count];
                    for (int i = 0; i < count; i++)
                    {
                        result[i] = (uint)Marshal.ReadInt32(ptr, i * sizeof(uint));
                    }
                    return result;
                }
            }
            finally
            {
                Marshal.FreeHGlobal(ptr);
            }
        }

        /// <summary>
        /// 형태소 ID로부터 형태소 정보를 조회합니다.
        /// </summary>
        /// <param name="morphId">형태소 ID</param>
        /// <returns>형태소 정보</returns>
        public Morpheme GetMorphemeInfo(uint morphId)
        {
            CString formPtr = KiwiCAPI.kiwi_get_morpheme_form_w(inst, morphId);
            if (formPtr == IntPtr.Zero) throw new KiwiException(Marshal.PtrToStringAnsi(KiwiCAPI.kiwi_error()));

            string form = Marshal.PtrToStringUni(formPtr);
            KiwiCAPI.kiwi_free_morpheme_form(formPtr);

            Morpheme morpheme = new Morpheme();
            var mi = KiwiCAPI.kiwi_get_morpheme_info(inst, morphId);

            morpheme.form = form;
            morpheme.tag = Marshal.PtrToStringAnsi(KiwiCAPI.kiwi_tag_to_string(inst, mi.tag));
            morpheme.senseId = mi.senseId;
            morpheme.userScore = mi.userScore;
            morpheme.lmMorphemeId = mi.lmMorphemeId;
            morpheme.origMorphemeId = mi.origMorphemeId;
            morpheme.dialect = (Dialect)mi.dialect;
            return morpheme;
        }

        /// <summary>
        /// 주어진 형태소와 가장 유사한 형태소들을 반환합니다.
        /// </summary>
        /// <param name="morphId">형태소 ID</param>
        /// <param name="topN">반환할 최대 개수</param>
        /// <returns>유사한 형태소 ID와 점수의 배열</returns>
        public (uint id, float score)[] MostSimilarWords(uint morphId, int topN = 10)
        {
            IntPtr ptr = Marshal.AllocHGlobal(Marshal.SizeOf<KiwiCAPI.SimilarityPair>() * topN);
            try
            {
                int count = KiwiCAPI.kiwi_cong_most_similar_words(inst, morphId, ptr, topN);
                if (count < 0) throw new KiwiException(Marshal.PtrToStringAnsi(KiwiCAPI.kiwi_error()));

                var result = new (uint, float)[count];
                for (int i = 0; i < count; i++)
                {
                    var pair = Marshal.PtrToStructure<KiwiCAPI.SimilarityPair>(ptr + i * Marshal.SizeOf<KiwiCAPI.SimilarityPair>());
                    result[i] = (pair.id, pair.score);
                }
                return result;
            }
            finally
            {
                Marshal.FreeHGlobal(ptr);
            }
        }

        /// <summary>
        /// 두 형태소 간의 유사도를 반환합니다.
        /// </summary>
        /// <param name="morphId1">첫 번째 형태소 ID</param>
        /// <param name="morphId2">두 번째 형태소 ID</param>
        /// <returns>유사도 점수</returns>
        public float WordSimilarity(uint morphId1, uint morphId2)
        {
            return KiwiCAPI.kiwi_cong_similarity(inst, morphId1, morphId2);
        }

        /// <summary>
        /// 주어진 문맥과 가장 유사한 문맥들을 반환합니다.
        /// </summary>
        /// <param name="contextId">문맥 ID</param>
        /// <param name="topN">반환할 최대 개수</param>
        /// <returns>유사한 문맥 ID와 점수의 배열</returns>
        public (uint id, float score)[] MostSimilarContexts(uint contextId, int topN = 10)
        {
            IntPtr ptr = Marshal.AllocHGlobal(Marshal.SizeOf<KiwiCAPI.SimilarityPair>() * topN);
            try
            {
                int count = KiwiCAPI.kiwi_cong_most_similar_contexts(inst, contextId, ptr, topN);
                if (count < 0) throw new KiwiException(Marshal.PtrToStringAnsi(KiwiCAPI.kiwi_error()));

                var result = new (uint, float)[count];
                for (int i = 0; i < count; i++)
                {
                    var pair = Marshal.PtrToStructure<KiwiCAPI.SimilarityPair>(ptr + i * Marshal.SizeOf<KiwiCAPI.SimilarityPair>());
                    result[i] = (pair.id, pair.score);
                }
                return result;
            }
            finally
            {
                Marshal.FreeHGlobal(ptr);
            }
        }

        /// <summary>
        /// 두 문맥 간의 유사도를 반환합니다.
        /// </summary>
        /// <param name="contextId1">첫 번째 문맥 ID</param>
        /// <param name="contextId2">두 번째 문맥 ID</param>
        /// <returns>유사도 점수</returns>
        public float ContextSimilarity(uint contextId1, uint contextId2)
        {
            return KiwiCAPI.kiwi_cong_context_similarity(inst, contextId1, contextId2);
        }

        /// <summary>
        /// 주어진 문맥으로부터 예측되는 다음 단어들을 반환합니다.
        /// </summary>
        /// <param name="contextId">문맥 ID</param>
        /// <param name="topN">반환할 최대 개수</param>
        /// <returns>예측된 단어 ID와 점수의 배열</returns>
        public (uint id, float score)[] PredictWordsFromContext(uint contextId, int topN = 10)
        {
            IntPtr ptr = Marshal.AllocHGlobal(Marshal.SizeOf<KiwiCAPI.SimilarityPair>() * topN);
            try
            {
                int count = KiwiCAPI.kiwi_cong_predict_words_from_context(inst, contextId, ptr, topN);
                if (count < 0) throw new KiwiException(Marshal.PtrToStringAnsi(KiwiCAPI.kiwi_error()));

                var result = new (uint, float)[count];
                for (int i = 0; i < count; i++)
                {
                    var pair = Marshal.PtrToStructure<KiwiCAPI.SimilarityPair>(ptr + i * Marshal.SizeOf<KiwiCAPI.SimilarityPair>());
                    result[i] = (pair.id, pair.score);
                }
                return result;
            }
            finally
            {
                Marshal.FreeHGlobal(ptr);
            }
        }

        /// <summary>
        /// 두 문맥의 차이로부터 예측되는 다음 단어들을 반환합니다.
        /// </summary>
        /// <param name="contextId">기본 문맥 ID</param>
        /// <param name="bgContextId">배경 문맥 ID</param>
        /// <param name="weight">가중치</param>
        /// <param name="topN">반환할 최대 개수</param>
        /// <returns>예측된 단어 ID와 점수의 배열</returns>
        public (uint id, float score)[] PredictWordsFromContextDiff(uint contextId, uint bgContextId, float weight, int topN = 10)
        {
            IntPtr ptr = Marshal.AllocHGlobal(Marshal.SizeOf<KiwiCAPI.SimilarityPair>() * topN);
            try
            {
                int count = KiwiCAPI.kiwi_cong_predict_words_from_context_diff(inst, contextId, bgContextId, weight, ptr, topN);
                if (count < 0) throw new KiwiException(Marshal.PtrToStringAnsi(KiwiCAPI.kiwi_error()));

                var result = new (uint, float)[count];
                for (int i = 0; i < count; i++)
                {
                    var pair = Marshal.PtrToStructure<KiwiCAPI.SimilarityPair>(ptr + i * Marshal.SizeOf<KiwiCAPI.SimilarityPair>());
                    result[i] = (pair.id, pair.score);
                }
                return result;
            }
            finally
            {
                Marshal.FreeHGlobal(ptr);
            }
        }

        /// <summary>
        /// 주어진 형태소 배열로부터 문맥 ID를 생성합니다.
        /// </summary>
        /// <param name="morphIds">형태소 ID 배열</param>
        /// <returns>문맥 ID</returns>
        public uint ToContextId(uint[] morphIds)
        {
            IntPtr ptr = Marshal.AllocHGlobal(sizeof(uint) * morphIds.Length);
            try
            {
                int[] intArray = new int[morphIds.Length];
                for (int i = 0; i < morphIds.Length; i++)
                {
                    intArray[i] = (int)morphIds[i];
                }
                Marshal.Copy(intArray, 0, ptr, morphIds.Length);
                return KiwiCAPI.kiwi_cong_to_context_id(inst, ptr, morphIds.Length);
            }
            finally
            {
                Marshal.FreeHGlobal(ptr);
            }
        }

        /// <summary>
        /// 문맥을 구성하고 있는 형태소 배열을 조회합니다.
        /// </summary>
        /// <param name="contextId">문맥 ID</param>
        /// <param name="maxSize">반환할 최대 개수</param>
        /// <returns>형태소 ID 배열</returns>
        public uint[] FromContextId(uint contextId, int maxSize = 100)
        {
            IntPtr ptr = Marshal.AllocHGlobal(sizeof(uint) * maxSize);
            try
            {
                int count = KiwiCAPI.kiwi_cong_from_context_id(inst, contextId, ptr, maxSize);
                if (count < 0) throw new KiwiException(Marshal.PtrToStringAnsi(KiwiCAPI.kiwi_error()));

                uint[] result = new uint[count];
                for (int i = 0; i < count; i++)
                {
                    result[i] = (uint)Marshal.ReadInt32(ptr, i * sizeof(uint));
                }
                return result;
            }
            finally
            {
                Marshal.FreeHGlobal(ptr);
            }
        }

        ~Kiwi()
        {
            if (inst != IntPtr.Zero)
            {
                if (KiwiCAPI.kiwi_close(inst) < 0) throw new KiwiException(Marshal.PtrToStringAnsi(KiwiCAPI.kiwi_error()));
            }
        }
        public static string TagToPOS(string tag)
        {
            if (tag == null) return null;
            tag = tag.ToLower();
            string suffix = "";
            if (tag.EndsWith("-i")) suffix = " (불규칙 활용)";
            else if (tag.EndsWith("-r")) suffix = " (규칙 활용)";

            if (tag == "nng") return "일반 명사";
            if (tag == "nnp") return "고유 명사";
            if (tag == "nnb") return "의존 명사";
            if (tag == "nr") return "수사";
            if (tag == "np") return "대명사";
            if (tag == "vv") return "동사" + suffix;
            if (tag == "va") return "형용사" + suffix;
            if (tag == "vx") return "보조 용언" + suffix;
            if (tag == "vcp") return "긍정 지정사";
            if (tag == "vcn") return "부정 지정사";
            if (tag == "mm") return "관형사";
            if (tag == "mag") return "일반 부사";
            if (tag == "maj") return "접속 부사";
            if (tag == "ic") return "감탄사";
            if (tag == "jks") return "주격 조사";
            if (tag == "jkc") return "보격 조사";
            if (tag == "jkg") return "관형격 조사";
            if (tag == "jko") return "목적격 조사";
            if (tag == "jkb") return "부사격 조사";
            if (tag == "jkv") return "호격 조사";
            if (tag == "jkq") return "인용격 조사";
            if (tag == "jx") return "보조사";
            if (tag == "jc") return "접속 조사";
            if (tag == "ep") return "선어말 어미";
            if (tag == "ef") return "종결 어미";
            if (tag == "ec") return "연결 어미";
            if (tag == "etn") return "명사형 전성 어미";
            if (tag == "etm") return "관형형 전성 어미";
            if (tag == "xpn") return "체언 접두사";
            if (tag == "xsn") return "명사 파생 접미사";
            if (tag == "xsv") return "동사 파생 접미사" + suffix;
            if (tag == "xsa") return "형용사 파생 접미사" + suffix;
            if (tag == "xsm") return "부사 파생 접미사";
            if (tag == "xr") return "어근";
            if (tag == "sf") return "종결 부호";
            if (tag == "sp") return "구분 부호";
            if (tag == "ss") return "인용 부호 및 괄호";
            if (tag == "sso") return "SS 중 여는 부호";
            if (tag == "ssc") return "SS 중 닫는 부호";
            if (tag == "se") return "줄임표";
            if (tag == "so") return "붙임표";
            if (tag == "sw") return "기타 특수 문자";
            if (tag == "sl") return "알파벳";
            if (tag == "sh") return "한자";
            if (tag == "sn") return "숫자";
            if (tag == "sb") return "순서 있는 글머리";
            if (tag == "un") return "분석 불능";
            if (tag == "w_url") return "URL 주소";
            if (tag == "w_email") return "이메일 주소";
            if (tag == "w_hashtag") return "해시태그";
            if (tag == "w_mention") return "멘션";
            if (tag == "w_serial") return "일련번호";
            if (tag == "w_emoji") return "이모지";
            if (tag == "z_coda") return "덧붙은 받침";
            if (tag == "z_siot") return "사이시옷";
            return null;
        }

        public static string DialectToString(Dialect dialect)
        {
            List<string> parts = new List<string>();
            if ((dialect & Dialect.Gyeonggi) != 0) parts.Add("경기");
            if ((dialect & Dialect.Chungcheong) != 0) parts.Add("충청");
            if ((dialect & Dialect.Gangwon) != 0) parts.Add("강원");
            if ((dialect & Dialect.Gyeongsang) != 0) parts.Add("경상");
            if ((dialect & Dialect.Jeolla) != 0) parts.Add("전라");
            if ((dialect & Dialect.Jeju) != 0) parts.Add("제주");
            if ((dialect & Dialect.Hwanghae) != 0) parts.Add("황해");
            if ((dialect & Dialect.Hamgyeong) != 0) parts.Add("함경");
            if ((dialect & Dialect.Pyeongan) != 0) parts.Add("평안");
            if ((dialect & Dialect.Archaic) != 0) parts.Add("옛말");

            if (parts.Count == 0) return "표준어";
            return string.Join(",", parts);
        }
    }
}
