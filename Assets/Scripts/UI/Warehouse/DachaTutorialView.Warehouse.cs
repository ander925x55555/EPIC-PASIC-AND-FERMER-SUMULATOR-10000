using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static WorkshopStyle;

internal sealed partial class DachaTutorialView
{
    private RectTransform warehouse, warehouseClose;
    private Image warehouseBackdrop;
    private RawImage warehouseImage;
    private Button openWorkbench, warehousePrevious, warehouseNext;
    private TextMeshProUGUI warehouseNote, warehousePageLabel, warehouseAmount;
    private WarehouseShelfPreview warehousePreview;
    private int warehousePage;
    private string warehouseCombNote;

    private void BuildWarehouse()
    {
        var veil = Rect(root, "Фон склада", Center, Center, Vector2.zero, Vector2.zero);
        veil.anchorMin = Vector2.zero; veil.anchorMax = Vector2.one;
        warehouseBackdrop = Fill(veil, new Color32(57,39,29,150),true);
        warehouse = Panel("Склад сарая",Center,Center,Vector2.zero,760,580);
        Heading(warehouse,"Склад сарая",22,15,255,34);
        warehouseAmount = Text(warehouse,"0 / 10",287,17,150,30,16,Muted,true,TextAlignmentOptions.Center);
        openWorkbench = WorkshopButton(warehouse,"К столу для мёда",474,15,220,34,OpenWorkbench,honey:true);
        warehouseClose = Box(warehouse,"Закрыть склад",707,16,33,32);
        var closeFace = Fill(warehouseClose,ToolIdle,true);
        Text(warehouseClose,"×",0,0,33,32,23,Headline,true,TextAlignmentOptions.Center);
        AddButton(closeFace).onClick.AddListener(CloseWarehouse);
        Rounded(Fill(Box(warehouse,"Рамка полок",19,61,722,412),Rule));
        warehouseImage = Box(warehouse,"3D-полки",20,62,720,410).gameObject.AddComponent<RawImage>();
        warehouseImage.raycastTarget=false;
        warehouseNote=Text(warehouse,"",23,483,714,24,14,Muted,false,TextAlignmentOptions.Center);
        warehousePageLabel=Heading(warehouse,"Соты",260,520,240,40);
        warehousePageLabel.alignment=TextAlignmentOptions.Center;
        warehousePrevious=WorkshopButton(warehouse,"",196,520,42,40,()=>SetWarehousePage(0),false);
        warehouseNext=WorkshopButton(warehouse,"",522,520,42,40,()=>SetWarehousePage(1),false);
        warehousePrevious.gameObject.name="Склад · стрелка влево";
        warehouseNext.gameObject.name="Склад · стрелка вправо";
        WarehouseArrow(warehousePrevious,false);
        WarehouseArrow(warehouseNext,true);
        CloseWarehouse();
    }

    private static void WarehouseArrow(Button button,bool right)
    {
        // Стрелки рисуем геометрией UI: их видимость не зависит от символов в шрифте.
        for(int part=0;part<2;part++)
        {
            var line=Rect((RectTransform)button.transform,"Стрелка",Center,Center,new Vector2(0,part==0?4.3f:-4.3f),new Vector2(15,3.5f));
            line.localRotation=Quaternion.Euler(0,0,(part==0?-45:45)*(right?1:-1));
            Fill(line,Headline,false);
        }
    }

    public void OpenWarehouse(int deposited)
    {
        warehousePage=0;
        warehouse.gameObject.SetActive(true);warehouseBackdrop.gameObject.SetActive(true);
        warehousePreview ??= new WarehouseShelfPreview(tutorial.Shed);
        warehouseImage.texture=warehousePreview.Texture;warehousePreview.SetOpen(true);
        warehouseCombNote=tutorial.CarriedCombs>0
            ? $"Склад полон. У кота осталось {tutorial.CarriedCombs}."
            : deposited>0?"Соты сложены на полки."
            : tutorial.OrderDelivered?"Из одной соты получится одна банка мёда."
            : "Отсюда компьютер берёт соты для заказов.";
        RefreshWarehouseStock();
    }

    private void SetWarehousePage(int page)
    {
        // Абсолютный номер исключает двойное переключение при обработке мыши и UnityEvent.
        warehousePage=Mathf.Clamp(page,0,1);RefreshWarehouseStock();
    }

    private void RefreshWarehouseStock()
    {
        bool jars=warehousePage==1;
        warehousePageLabel.text=jars?"Банки мёда":"Соты";
        warehouseNote.text=jars?"Готовые банки с наклейками. На полках — до 10 банок.":warehouseCombNote;
        warehousePrevious.gameObject.SetActive(jars);warehouseNext.gameObject.SetActive(!jars);
        var stock=jars?tutorial.Shed.Jars:tutorial.Shed.Stock;
        warehouseAmount.SetText("{0} / {1}",(float)stock.TotalCount,(float)stock.Capacity);
        openWorkbench.gameObject.SetActive(tutorial.OrderDelivered);
        // Витрина только читает склад: просмотр и перелистывание не меняют запасы.
        warehousePreview?.Refresh(jars,choices);
    }

    private void CloseWarehouse()
    {
        warehouse.gameObject.SetActive(false);warehouseBackdrop.gameObject.SetActive(false);
        warehousePreview?.SetOpen(false);closedModalFrame=Time.frameCount;
    }
}
